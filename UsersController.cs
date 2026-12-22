using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор")]
public sealed class UsersController : Controller
{
    private readonly AppDbContext _db;
    private readonly PasswordHasher<User> _hasher = new();
    public UsersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        List<User> users = await _db.Users.Include(x => x.Role).OrderBy(x => x.Login).ToListAsync();
        return View(users);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        UserFormViewModel model = new() { IsActive = true };
        await LoadLists(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UserFormViewModel model)
    {
        if (string.IsNullOrWhiteSpace(model.Password) || model.Password.Length < 8)
            ModelState.AddModelError(nameof(model.Password), "Для новой учётной записи пароль должен содержать не менее 8 символов.");
        if (await _db.Users.AnyAsync(x => x.Login == model.Login))
            ModelState.AddModelError(nameof(model.Login), "Такой логин уже используется.");
        if (!await IsValidLink(model.RoleId, model.SubscriberId, model.EmployeeId))
            ModelState.AddModelError(string.Empty, "Связанный профиль не соответствует выбранной роли или уже привязан к другой учётной записи.");

        if (!ModelState.IsValid)
        {
            await LoadLists(model);
            return View("Form", model);
        }

        User user = new()
        {
            Login = model.Login.Trim(), Email = model.Email?.Trim(), RoleId = model.RoleId,
            IsActive = model.IsActive, CreatedAt = DateTime.UtcNow
        };
        user.PasswordHash = _hasher.HashPassword(user, model.Password!);
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        _db.Users.Add(user);
        await _db.SaveChangesAsync();
        await LinkProfile(user, model.SubscriberId, model.EmployeeId);
        await transaction.CommitAsync();
        TempData["Success"] = "Учётная запись создана.";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        User? user = await _db.Users.FirstOrDefaultAsync(x => x.UserId == id);
        if (user == null) return NotFound();
        UserFormViewModel model = new()
        {
            UserId = user.UserId, Login = user.Login, Email = user.Email, RoleId = user.RoleId, IsActive = user.IsActive,
            SubscriberId = await _db.Subscribers.Where(x => x.UserId == id).Select(x => (int?)x.SubscriberId).FirstOrDefaultAsync(),
            EmployeeId = await _db.Employees.Where(x => x.UserId == id).Select(x => (int?)x.EmployeeId).FirstOrDefaultAsync()
        };
        await LoadLists(model);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UserFormViewModel model)
    {
        if (!model.UserId.HasValue) return BadRequest();
        User? user = await _db.Users.FirstOrDefaultAsync(x => x.UserId == model.UserId.Value);
        if (user == null) return NotFound();
        if (await _db.Users.AnyAsync(x => x.Login == model.Login && x.UserId != user.UserId))
            ModelState.AddModelError(nameof(model.Login), "Такой логин уже используется.");
        if (!string.IsNullOrWhiteSpace(model.Password) && model.Password.Length < 8)
            ModelState.AddModelError(nameof(model.Password), "Пароль должен содержать не менее 8 символов.");
        if (!await IsValidLink(model.RoleId, model.SubscriberId, model.EmployeeId, user.UserId))
            ModelState.AddModelError(string.Empty, "Связанный профиль не соответствует выбранной роли или уже привязан к другой учётной записи.");
        if (user.UserId == CurrentUserId() && !model.IsActive)
            ModelState.AddModelError(nameof(model.IsActive), "Нельзя отключить собственную учётную запись.");

        Role? currentRole = await _db.Roles.FindAsync(user.RoleId);
        Role? targetRole = await _db.Roles.FindAsync(model.RoleId);
        if (currentRole?.Name == "Администратор" && user.IsActive
            && (targetRole?.Name != "Администратор" || !model.IsActive))
        {
            int otherActiveAdministrators = await _db.Users.CountAsync(x => x.IsActive
                && x.UserId != user.UserId && x.Role != null && x.Role.Name == "Администратор");
            if (otherActiveAdministrators == 0)
                ModelState.AddModelError(string.Empty, "Нельзя отключить или изменить роль последнего активного администратора.");
        }

        if (!ModelState.IsValid)
        {
            await LoadLists(model);
            return View("Form", model);
        }

        user.Login = model.Login.Trim();
        user.Email = model.Email?.Trim();
        user.RoleId = model.RoleId;
        user.IsActive = model.IsActive;
        if (!string.IsNullOrWhiteSpace(model.Password)) user.PasswordHash = _hasher.HashPassword(user, model.Password);
        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        await _db.SaveChangesAsync();
        await LinkProfile(user, model.SubscriberId, model.EmployeeId);
        await transaction.CommitAsync();
        TempData["Success"] = "Учётная запись обновлена.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(UserFormViewModel model)
    {
        model.Roles = await _db.Roles.OrderBy(x => x.RoleId).ToListAsync();
        model.UnlinkedSubscribers = await _db.Subscribers.Where(x => x.UserId == null || x.UserId == model.UserId)
            .OrderBy(x => x.FullName).ToListAsync();
        model.UnlinkedEmployees = await _db.Employees.Where(x => x.UserId == null || x.UserId == model.UserId)
            .OrderBy(x => x.FullName).ToListAsync();
    }

    private async Task<bool> IsValidLink(int roleId, int? subscriberId, int? employeeId, int? currentUserId = null)
    {
        Role? role = await _db.Roles.FindAsync(roleId);
        if (role == null || (subscriberId.HasValue && employeeId.HasValue)) return false;
        if (role.Name == "Абонент")
        {
            if (employeeId.HasValue) return false;
            if (!subscriberId.HasValue) return true;
            return await _db.Subscribers.AnyAsync(x => x.SubscriberId == subscriberId && (x.UserId == null || x.UserId == currentUserId));
        }
        if (role.Name == "Технический специалист")
        {
            if (subscriberId.HasValue) return false;
            if (!employeeId.HasValue) return true;
            return await _db.Employees.AnyAsync(x => x.EmployeeId == employeeId && (x.UserId == null || x.UserId == currentUserId));
        }
        return !subscriberId.HasValue && !employeeId.HasValue;
    }

    private async Task LinkProfile(User user, int? subscriberId, int? employeeId)
    {
        Subscriber? oldSubscriber = await _db.Subscribers.FirstOrDefaultAsync(x => x.UserId == user.UserId);
        Employee? oldEmployee = await _db.Employees.FirstOrDefaultAsync(x => x.UserId == user.UserId);
        if (oldSubscriber != null) oldSubscriber.UserId = null;
        if (oldEmployee != null) oldEmployee.UserId = null;
        if (subscriberId.HasValue)
        {
            Subscriber? subscriber = await _db.Subscribers.FindAsync(subscriberId.Value);
            if (subscriber != null) subscriber.UserId = user.UserId;
        }
        if (employeeId.HasValue)
        {
            Employee? employee = await _db.Employees.FindAsync(employeeId.Value);
            if (employee != null) employee.UserId = user.UserId;
        }
        await _db.SaveChangesAsync();
    }

    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
}
