using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор,Оператор технической поддержки,Диспетчер")]
public sealed class SubscribersController : Controller
{
    private readonly AppDbContext _db;
    public SubscribersController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string? search)
    {
        IQueryable<Subscriber> query = _db.Subscribers.Include(x => x.District).Include(x => x.User);
        if (!string.IsNullOrWhiteSpace(search)) query = query.Where(x => x.FullName.Contains(search) || (x.Phone != null && x.Phone.Contains(search)));
        ViewBag.Search = search;
        return View(await query.OrderBy(x => x.FullName).ToListAsync());
    }

    [Authorize(Roles = "Администратор,Оператор технической поддержки")]
    [HttpGet]
    public async Task<IActionResult> Create()
    {
        SubscriberFormViewModel model = new();
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор,Оператор технической поддержки")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SubscriberFormViewModel model)
    {
        if (!await _db.Districts.AnyAsync(x => x.DistrictId == model.DistrictId))
            ModelState.AddModelError(nameof(model.DistrictId), "Выберите существующий район.");
        if (model.UserId.HasValue && !await _db.Users.AnyAsync(x => x.UserId == model.UserId && x.Role!.Name == "Абонент" && x.IsActive && !_db.Subscribers.Any(s => s.UserId == x.UserId)))
            ModelState.AddModelError(nameof(model.UserId), "Выберите свободную активную учётную запись с ролью «Абонент».");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }
        _db.Subscribers.Add(new Subscriber
        {
            UserId = model.UserId, FullName = model.FullName.Trim(), Phone = model.Phone?.Trim(),
            Address = model.Address.Trim(), DistrictId = model.DistrictId, CreatedAt = DateTime.UtcNow
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Профиль абонента создан.";
        return RedirectToAction(nameof(Index));
    }

    [Authorize(Roles = "Администратор,Оператор технической поддержки")]
    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        Subscriber? item = await _db.Subscribers.FindAsync(id);
        if (item == null) return NotFound();
        SubscriberFormViewModel model = new()
        {
            SubscriberId = item.SubscriberId, UserId = item.UserId, FullName = item.FullName,
            Phone = item.Phone, Address = item.Address, DistrictId = item.DistrictId
        };
        await LoadLists(model);
        return View("Form", model);
    }

    [Authorize(Roles = "Администратор,Оператор технической поддержки")]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(SubscriberFormViewModel model)
    {
        if (!model.SubscriberId.HasValue) return BadRequest();
        Subscriber? item = await _db.Subscribers.FindAsync(model.SubscriberId.Value);
        if (item == null) return NotFound();
        if (!await _db.Districts.AnyAsync(x => x.DistrictId == model.DistrictId))
            ModelState.AddModelError(nameof(model.DistrictId), "Выберите существующий район.");
        if (model.UserId.HasValue && !await _db.Users.AnyAsync(x => x.UserId == model.UserId && x.Role!.Name == "Абонент" && x.IsActive && (!_db.Subscribers.Any(s => s.UserId == x.UserId) || x.UserId == item.UserId)))
            ModelState.AddModelError(nameof(model.UserId), "Выберите свободную активную учётную запись с ролью «Абонент».");
        if (!ModelState.IsValid) { await LoadLists(model); return View("Form", model); }
        item.UserId = model.UserId;
        item.FullName = model.FullName.Trim();
        item.Phone = model.Phone?.Trim();
        item.Address = model.Address.Trim();
        item.DistrictId = model.DistrictId;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Профиль абонента обновлён.";
        return RedirectToAction(nameof(Index));
    }

    private async Task LoadLists(SubscriberFormViewModel model)
    {
        model.Districts = await _db.Districts.OrderBy(x => x.Name).ToListAsync();
        model.SubscriberUsers = await _db.Users.Include(x => x.Role)
            .Where(x => x.IsActive && x.Role!.Name == "Абонент" && (!_db.Subscribers.Any(s => s.UserId == x.UserId) || x.UserId == model.UserId))
            .OrderBy(x => x.Login).ToListAsync();
    }
}
