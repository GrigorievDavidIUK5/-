using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор,Диспетчер,Технический специалист")]
public sealed class EquipmentController : Controller
{
    private readonly AppDbContext _db;
    public EquipmentController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        IQueryable<NetworkEquipment> query = _db.NetworkEquipment.Include(x => x.EquipmentType).Include(x => x.District);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.Name.Contains(search) || (x.InventoryNumber != null && x.InventoryNumber.Contains(search)));
        ViewBag.Search = search;
        ViewBag.CanEdit = User.IsInRole("Администратор");
        return View(await query.OrderBy(x => x.Name).ToListAsync());
    }

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        EquipmentFormViewModel model = new();
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EquipmentFormViewModel model)
    {
        model.InventoryNumber = string.IsNullOrWhiteSpace(model.InventoryNumber) ? null : model.InventoryNumber.Trim();
        if (!await _db.EquipmentTypes.AnyAsync(x => x.EquipmentTypeId == model.EquipmentTypeId)
            || !await _db.Districts.AnyAsync(x => x.DistrictId == model.DistrictId))
            ModelState.AddModelError(string.Empty, "Выберите существующий тип оборудования и район.");
        if (model.InventoryNumber != null && await _db.NetworkEquipment.AnyAsync(x => x.InventoryNumber == model.InventoryNumber))
            ModelState.AddModelError(nameof(model.InventoryNumber), "Инвентарный номер уже используется.");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }
        _db.NetworkEquipment.Add(new NetworkEquipment
        {
            Name = model.Name.Trim(), InventoryNumber = model.InventoryNumber?.Trim(), Address = model.Address?.Trim(),
            Description = model.Description?.Trim(), EquipmentTypeId = model.EquipmentTypeId,
            DistrictId = model.DistrictId, IsActive = model.IsActive
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Оборудование добавлено.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Администратор")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        NetworkEquipment? item = await _db.NetworkEquipment.FindAsync(id);
        if (item == null) return NotFound();
        EquipmentFormViewModel model = new()
        {
            EquipmentId = item.EquipmentId, Name = item.Name, InventoryNumber = item.InventoryNumber,
            Address = item.Address, Description = item.Description, EquipmentTypeId = item.EquipmentTypeId,
            DistrictId = item.DistrictId, IsActive = item.IsActive
        };
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EquipmentFormViewModel model)
    {
        if (!model.EquipmentId.HasValue) return BadRequest();
        NetworkEquipment? item = await _db.NetworkEquipment.FindAsync(model.EquipmentId.Value);
        if (item == null) return NotFound();
        model.InventoryNumber = string.IsNullOrWhiteSpace(model.InventoryNumber) ? null : model.InventoryNumber.Trim();
        if (!await _db.EquipmentTypes.AnyAsync(x => x.EquipmentTypeId == model.EquipmentTypeId)
            || !await _db.Districts.AnyAsync(x => x.DistrictId == model.DistrictId))
            ModelState.AddModelError(string.Empty, "Выберите существующий тип оборудования и район.");
        if (model.InventoryNumber != null && await _db.NetworkEquipment.AnyAsync(x => x.InventoryNumber == model.InventoryNumber && x.EquipmentId != item.EquipmentId))
            ModelState.AddModelError(nameof(model.InventoryNumber), "Инвентарный номер уже используется.");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }
        item.Name = model.Name.Trim(); item.InventoryNumber = model.InventoryNumber?.Trim();
        item.Address = model.Address?.Trim(); item.Description = model.Description?.Trim();
        item.EquipmentTypeId = model.EquipmentTypeId; item.DistrictId = model.DistrictId; item.IsActive = model.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Данные оборудования обновлены.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Администратор")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(int id)
    {
        NetworkEquipment? item = await _db.NetworkEquipment.FindAsync(id);
        if (item == null) return NotFound();
        item.IsActive = !item.IsActive;
        await _db.SaveChangesAsync();
        TempData["Success"] = item.IsActive ? "Оборудование возвращено в эксплуатацию." : "Оборудование выведено из эксплуатации.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(EquipmentFormViewModel model)
    {
        model.Types = await _db.EquipmentTypes.OrderBy(x => x.Name).ToListAsync();
        model.Districts = await _db.Districts.OrderBy(x => x.Name).ToListAsync();
    }
}
