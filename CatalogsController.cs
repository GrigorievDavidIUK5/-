using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор")]
public sealed class CatalogsController : Controller
{
    private readonly AppDbContext _db;
    public CatalogsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index(string catalog)
    {
        if (!IsValidCatalog(catalog)) return NotFound();
        CatalogIndexViewModel model = await ReadCatalog(catalog);
        return View(model);
    }

    [HttpGet]
    public IActionResult Create(string catalog)
    {
        if (!IsValidCatalog(catalog) || catalog == "statuses") return NotFound();
        CatalogItemViewModel model = new() { Catalog = catalog, CatalogTitle = CatalogTitle(catalog) };
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CatalogItemViewModel model)
    {
        if (model.Catalog == "priorities" && (!model.ResponseTime.HasValue || model.ResponseTime <= 0))
            ModelState.AddModelError(nameof(model.ResponseTime), "Укажите положительное время реакции в минутах.");
        if (!IsValidCatalog(model.Catalog) || model.Catalog == "statuses") return NotFound();
        if (!ModelState.IsValid) { model.CatalogTitle = CatalogTitle(model.Catalog); return View("Form", model); }
        if (await NameExists(model.Catalog, model.Name))
        {
            ModelState.AddModelError(nameof(model.Name), "Запись с таким названием уже существует.");
            model.CatalogTitle = CatalogTitle(model.Catalog);
            return View("Form", model);
        }
        AddCatalogItem(model);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Запись справочника добавлена.";
        return RedirectToAction(nameof(Index), new { catalog = model.Catalog });
    }

    [HttpGet]
    public async Task<IActionResult> Edit(string catalog, int id)
    {
        CatalogItemViewModel? model = await GetCatalogItem(catalog, id);
        if (model == null) return NotFound();
        model.Catalog = catalog;
        model.CatalogTitle = CatalogTitle(catalog);
        return View("Form", model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(CatalogItemViewModel model)
    {
        if (!IsValidCatalog(model.Catalog) || !model.Id.HasValue) return NotFound();
        if (model.Catalog == "statuses")
        {
            RequestStatus? existingStatus = await _db.RequestStatuses.FindAsync(model.Id.Value);
            string[] protectedStatuses = { "Новое", "На обработке", "Назначено", "В работе", "Закрыто" };
            if (existingStatus != null && protectedStatuses.Contains(existingStatus.Name) && existingStatus.Name != model.Name)
                ModelState.AddModelError(nameof(model.Name), "Название системного статуса нельзя менять: оно используется в правилах обработки.");
        }
        if (model.Catalog == "priorities" && (!model.ResponseTime.HasValue || model.ResponseTime <= 0))
            ModelState.AddModelError(nameof(model.ResponseTime), "Укажите положительное время реакции в минутах.");
        if (await NameExists(model.Catalog, model.Name, model.Id))
            ModelState.AddModelError(nameof(model.Name), "Запись с таким названием уже существует.");
        if (!ModelState.IsValid) { model.CatalogTitle = CatalogTitle(model.Catalog); return View("Form", model); }
        if (!await UpdateCatalogItem(model)) return NotFound();
        await _db.SaveChangesAsync();
        TempData["Success"] = "Запись справочника обновлена.";
        return RedirectToAction(nameof(Index), new { catalog = model.Catalog });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(string catalog, int id)
    {
        if (!IsValidCatalog(catalog)) return NotFound();
        if (catalog == "statuses")
        {
            RequestStatus? status = await _db.RequestStatuses.FindAsync(id);
            if (status != null && new[] { "Новое", "На обработке", "Назначено", "В работе", "Закрыто" }.Contains(status.Name))
            {
                TempData["Error"] = "Системный статус нельзя удалить, так как он входит в жизненный цикл обращения.";
                return RedirectToAction(nameof(Index), new { catalog });
            }
        }
        object? entity = catalog switch
        {
            "districts" => await _db.Districts.FindAsync(id),
            "specializations" => await _db.Specializations.FindAsync(id),
            "equipment-types" => await _db.EquipmentTypes.FindAsync(id),
            "categories" => await _db.RequestCategories.FindAsync(id),
            "priorities" => await _db.Priorities.FindAsync(id),
            "statuses" => await _db.RequestStatuses.FindAsync(id),
            "causes" => await _db.FailureCauses.FindAsync(id),
            _ => null
        };
        if (entity == null) return NotFound();
        _db.Remove(entity);
        try
        {
            await _db.SaveChangesAsync();
            TempData["Success"] = "Запись удалена.";
        }
        catch (DbUpdateException)
        {
            _db.Entry(entity).State = EntityState.Unchanged;
            TempData["Error"] = "Запись используется в других данных и не может быть удалена. Измените её название или оставьте в справочнике.";
        }
        return RedirectToAction(nameof(Index), new { catalog });
    }

    private async Task<CatalogIndexViewModel> ReadCatalog(string catalog)
    {
        CatalogIndexViewModel model = new() { Catalog = catalog, Title = CatalogTitle(catalog) };
        model.Items = catalog switch
        {
            "districts" => await _db.Districts.OrderBy(x => x.Name).Select(x => new CatalogItemViewModel { Id = x.DistrictId, Name = x.Name, Description = x.Description }).ToListAsync(),
            "specializations" => await _db.Specializations.OrderBy(x => x.Name).Select(x => new CatalogItemViewModel { Id = x.SpecializationId, Name = x.Name, Description = x.Description }).ToListAsync(),
            "equipment-types" => await _db.EquipmentTypes.OrderBy(x => x.Name).Select(x => new CatalogItemViewModel { Id = x.EquipmentTypeId, Name = x.Name, Description = x.Description }).ToListAsync(),
            "categories" => await _db.RequestCategories.OrderBy(x => x.Name).Select(x => new CatalogItemViewModel { Id = x.CategoryId, Name = x.Name, Description = x.Description }).ToListAsync(),
            "priorities" => await _db.Priorities.OrderBy(x => x.PriorityId).Select(x => new CatalogItemViewModel { Id = x.PriorityId, Name = x.Name, Description = x.Description, ResponseTime = x.ResponseTime }).ToListAsync(),
            "statuses" => await _db.RequestStatuses.OrderBy(x => x.StatusId).Select(x => new CatalogItemViewModel { Id = x.StatusId, Name = x.Name, Description = x.Description }).ToListAsync(),
            "causes" => await _db.FailureCauses.OrderBy(x => x.Name).Select(x => new CatalogItemViewModel { Id = x.CauseId, Name = x.Name, Description = x.Description }).ToListAsync(),
            _ => throw new ArgumentException("Неизвестный справочник.")
        };
        return model;
    }

    private async Task<CatalogItemViewModel?> GetCatalogItem(string catalog, int id) => catalog switch
    {
        "districts" => await _db.Districts.Where(x => x.DistrictId == id).Select(x => new CatalogItemViewModel { Id = x.DistrictId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        "specializations" => await _db.Specializations.Where(x => x.SpecializationId == id).Select(x => new CatalogItemViewModel { Id = x.SpecializationId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        "equipment-types" => await _db.EquipmentTypes.Where(x => x.EquipmentTypeId == id).Select(x => new CatalogItemViewModel { Id = x.EquipmentTypeId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        "categories" => await _db.RequestCategories.Where(x => x.CategoryId == id).Select(x => new CatalogItemViewModel { Id = x.CategoryId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        "priorities" => await _db.Priorities.Where(x => x.PriorityId == id).Select(x => new CatalogItemViewModel { Id = x.PriorityId, Name = x.Name, Description = x.Description, ResponseTime = x.ResponseTime }).FirstOrDefaultAsync(),
        "statuses" => await _db.RequestStatuses.Where(x => x.StatusId == id).Select(x => new CatalogItemViewModel { Id = x.StatusId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        "causes" => await _db.FailureCauses.Where(x => x.CauseId == id).Select(x => new CatalogItemViewModel { Id = x.CauseId, Name = x.Name, Description = x.Description }).FirstOrDefaultAsync(),
        _ => null
    };

    private void AddCatalogItem(CatalogItemViewModel model)
    {
        switch (model.Catalog)
        {
            case "districts": _db.Districts.Add(new District { Name = model.Name.Trim(), Description = model.Description }); break;
            case "specializations": _db.Specializations.Add(new Specialization { Name = model.Name.Trim(), Description = model.Description }); break;
            case "equipment-types": _db.EquipmentTypes.Add(new EquipmentType { Name = model.Name.Trim(), Description = model.Description }); break;
            case "categories": _db.RequestCategories.Add(new RequestCategory { Name = model.Name.Trim(), Description = model.Description }); break;
            case "priorities": _db.Priorities.Add(new Priority { Name = model.Name.Trim(), Description = model.Description, ResponseTime = model.ResponseTime }); break;
            case "statuses": _db.RequestStatuses.Add(new RequestStatus { Name = model.Name.Trim(), Description = model.Description }); break;
            case "causes": _db.FailureCauses.Add(new FailureCause { Name = model.Name.Trim(), Description = model.Description }); break;
        }
    }

    private async Task<bool> UpdateCatalogItem(CatalogItemViewModel model)
    {
        switch (model.Catalog)
        {
            case "districts": District? d = await _db.Districts.FindAsync(model.Id); if (d == null) return false; d.Name = model.Name.Trim(); d.Description = model.Description; break;
            case "specializations": Specialization? s = await _db.Specializations.FindAsync(model.Id); if (s == null) return false; s.Name = model.Name.Trim(); s.Description = model.Description; break;
            case "equipment-types": EquipmentType? t = await _db.EquipmentTypes.FindAsync(model.Id); if (t == null) return false; t.Name = model.Name.Trim(); t.Description = model.Description; break;
            case "categories": RequestCategory? c = await _db.RequestCategories.FindAsync(model.Id); if (c == null) return false; c.Name = model.Name.Trim(); c.Description = model.Description; break;
            case "priorities": Priority? p = await _db.Priorities.FindAsync(model.Id); if (p == null) return false; p.Name = model.Name.Trim(); p.Description = model.Description; p.ResponseTime = model.ResponseTime; break;
            case "statuses": RequestStatus? st = await _db.RequestStatuses.FindAsync(model.Id); if (st == null) return false; st.Name = model.Name.Trim(); st.Description = model.Description; break;
            case "causes": FailureCause? f = await _db.FailureCauses.FindAsync(model.Id); if (f == null) return false; f.Name = model.Name.Trim(); f.Description = model.Description; break;
            default: return false;
        }
        return true;
    }

    private async Task<bool> NameExists(string catalog, string name, int? exceptId = null) => catalog switch
    {
        "districts" => await _db.Districts.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.DistrictId != exceptId)),
        "specializations" => await _db.Specializations.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.SpecializationId != exceptId)),
        "equipment-types" => await _db.EquipmentTypes.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.EquipmentTypeId != exceptId)),
        "categories" => await _db.RequestCategories.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.CategoryId != exceptId)),
        "priorities" => await _db.Priorities.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.PriorityId != exceptId)),
        "statuses" => await _db.RequestStatuses.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.StatusId != exceptId)),
        "causes" => await _db.FailureCauses.AnyAsync(x => x.Name == name && (!exceptId.HasValue || x.CauseId != exceptId)),
        _ => true
    };

    private static bool IsValidCatalog(string catalog) => catalog is "districts" or "specializations" or "equipment-types" or "categories" or "priorities" or "statuses" or "causes";
    private static string CatalogTitle(string catalog) => catalog switch
    {
        "districts" => "Районы", "specializations" => "Специализации", "equipment-types" => "Типы оборудования",
        "categories" => "Категории обращений", "priorities" => "Приоритеты", "statuses" => "Статусы обращений",
        "causes" => "Причины неисправностей", _ => "Справочник"
    };
}
