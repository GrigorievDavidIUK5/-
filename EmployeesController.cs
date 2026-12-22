using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор,Диспетчер")]
public sealed class EmployeesController : Controller
{
    private readonly AppDbContext _db;
    public EmployeesController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        List<Employee> employees = await _db.Employees.Include(x => x.User)
            .Include(x => x.Districts).ThenInclude(x => x.District)
            .Include(x => x.Specializations).ThenInclude(x => x.Specialization)
            .OrderBy(x => x.FullName).ToListAsync();
        return View(employees);
    }

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        EmployeeFormViewModel model = new();
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EmployeeFormViewModel model)
    {
        ValidatePrimarySelection(model);
        await ValidateSelectedReferencesAsync(model);
        if (!await IsValidTechnicalUser(model.UserId)) ModelState.AddModelError(nameof(model.UserId), "Выберите свободную учётную запись технического специалиста.");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }

        Employee item = new()
        {
            UserId = model.UserId, FullName = model.FullName.Trim(), Phone = model.Phone?.Trim(),
            Position = model.Position?.Trim(), HireDate = model.HireDate, IsActive = model.IsActive
        };
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        _db.Employees.Add(item);
        await _db.SaveChangesAsync();
        await SaveRelations(item.EmployeeId, model);
        await transaction.CommitAsync();
        TempData["Success"] = "Сотрудник создан.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Employee? item = await _db.Employees.Include(x => x.Districts).Include(x => x.Specializations).FirstOrDefaultAsync(x => x.EmployeeId == id);
        if (item == null) return NotFound();
        EmployeeFormViewModel model = new()
        {
            EmployeeId = item.EmployeeId, UserId = item.UserId, FullName = item.FullName, Phone = item.Phone,
            Position = item.Position, HireDate = item.HireDate, IsActive = item.IsActive,
            DistrictIds = item.Districts.Select(x => x.DistrictId).ToArray(),
            PrimaryDistrictId = item.Districts.FirstOrDefault(x => x.IsPrimary)?.DistrictId,
            SpecializationIds = item.Specializations.Select(x => x.SpecializationId).ToArray(),
            PrimarySpecializationId = item.Specializations.FirstOrDefault(x => x.IsPrimary)?.SpecializationId
        };
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EmployeeFormViewModel model)
    {
        if (!model.EmployeeId.HasValue) return BadRequest();
        Employee? item = await _db.Employees.Include(x => x.Districts).Include(x => x.Specializations)
            .FirstOrDefaultAsync(x => x.EmployeeId == model.EmployeeId.Value);
        if (item == null) return NotFound();
        ValidatePrimarySelection(model);
        await ValidateSelectedReferencesAsync(model);
        if (!await IsValidTechnicalUser(model.UserId, item.EmployeeId)) ModelState.AddModelError(nameof(model.UserId), "Выберите свободную учётную запись технического специалиста.");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }

        item.UserId = model.UserId;
        item.FullName = model.FullName.Trim(); item.Phone = model.Phone?.Trim();
        item.Position = model.Position?.Trim(); item.HireDate = model.HireDate; item.IsActive = model.IsActive;
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        await _db.SaveChangesAsync();
        await SaveRelations(item.EmployeeId, model);
        await transaction.CommitAsync();
        TempData["Success"] = "Данные сотрудника обновлены.";
        return RedirectToAction(nameof(Index));
    }

    private void ValidatePrimarySelection(EmployeeFormViewModel model)
    {
        if (model.DistrictIds.Length == 0)
            ModelState.AddModelError(nameof(model.DistrictIds), "Выберите хотя бы один район обслуживания.");
        if (!model.PrimaryDistrictId.HasValue || !model.DistrictIds.Contains(model.PrimaryDistrictId.Value))
            ModelState.AddModelError(nameof(model.PrimaryDistrictId), "Выберите один основной район из списка районов сотрудника.");
        if (model.SpecializationIds.Length == 0)
            ModelState.AddModelError(nameof(model.SpecializationIds), "Выберите хотя бы одну специализацию.");
        if (!model.PrimarySpecializationId.HasValue || !model.SpecializationIds.Contains(model.PrimarySpecializationId.Value))
            ModelState.AddModelError(nameof(model.PrimarySpecializationId), "Выберите одну основную специализацию из списка специализаций сотрудника.");
        if (model.DistrictIds.Distinct().Count() != model.DistrictIds.Length || model.SpecializationIds.Distinct().Count() != model.SpecializationIds.Length)
            ModelState.AddModelError(string.Empty, "Повторяющиеся значения в списках недопустимы.");
    }

    private async Task ValidateSelectedReferencesAsync(EmployeeFormViewModel model)
    {
        int districtCount = await _db.Districts.CountAsync(x => model.DistrictIds.Contains(x.DistrictId));
        int specializationCount = await _db.Specializations.CountAsync(x => model.SpecializationIds.Contains(x.SpecializationId));
        if (districtCount != model.DistrictIds.Distinct().Count())
            ModelState.AddModelError(nameof(model.DistrictIds), "В списке районов есть несуществующее значение.");
        if (specializationCount != model.SpecializationIds.Distinct().Count())
            ModelState.AddModelError(nameof(model.SpecializationIds), "В списке специализаций есть несуществующее значение.");
    }

    private async Task<bool> IsValidTechnicalUser(int? userId, int? currentEmployeeId = null)
    {
        if (!userId.HasValue) return true;
        return await _db.Users.AnyAsync(x => x.UserId == userId && x.IsActive && x.Role!.Name == "Технический специалист"
            && (!_db.Employees.Any(e => e.UserId == x.UserId) || _db.Employees.Any(e => e.UserId == x.UserId && e.EmployeeId == currentEmployeeId)));
    }

    private async Task LoadLists(EmployeeFormViewModel model)
    {
        model.Districts = await _db.Districts.OrderBy(x => x.Name).ToListAsync();
        model.Specializations = await _db.Specializations.OrderBy(x => x.Name).ToListAsync();
        model.TechnicalUsers = await _db.Users.Include(x => x.Role)
            .Where(x => x.IsActive && x.Role!.Name == "Технический специалист" && (!_db.Employees.Any(e => e.UserId == x.UserId) || x.UserId == model.UserId))
            .OrderBy(x => x.Login).ToListAsync();
    }

    private async Task SaveRelations(int employeeId, EmployeeFormViewModel model)
    {
        List<EmployeeDistrict> oldDistricts = await _db.EmployeeDistricts.Where(x => x.EmployeeId == employeeId).ToListAsync();
        List<EmployeeSpecialization> oldSpecs = await _db.EmployeeSpecializations.Where(x => x.EmployeeId == employeeId).ToListAsync();
        _db.EmployeeDistricts.RemoveRange(oldDistricts);
        _db.EmployeeSpecializations.RemoveRange(oldSpecs);
        await _db.SaveChangesAsync();
        foreach (int id in model.DistrictIds.Distinct())
            _db.EmployeeDistricts.Add(new EmployeeDistrict { EmployeeId = employeeId, DistrictId = id, IsPrimary = model.PrimaryDistrictId == id });
        foreach (int id in model.SpecializationIds.Distinct())
            _db.EmployeeSpecializations.Add(new EmployeeSpecialization { EmployeeId = employeeId, SpecializationId = id, IsPrimary = model.PrimarySpecializationId == id });
        await _db.SaveChangesAsync();
    }
}
