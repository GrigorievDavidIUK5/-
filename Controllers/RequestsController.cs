using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.Models;
using NetIncident.Services;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize]
public sealed class RequestsController : Controller
{
    private readonly AppDbContext _db;
    private readonly RequestWorkflowService _workflow;
    private readonly AuditService _audit;

    public RequestsController(AppDbContext db, RequestWorkflowService workflow, AuditService audit)
    {
        _db = db;
        _workflow = workflow;
        _audit = audit;
    }

    public async Task<IActionResult> Index(string? search, int? statusId, int? priorityId)
    {
        IQueryable<ServiceRequest> query = _db.Requests;
        ApplyVisibilityFilter(ref query);

        if (!string.IsNullOrWhiteSpace(search))
        {
            string pattern = search.Trim();
            int? requestNumber = int.TryParse(pattern, out int parsedNumber) ? parsedNumber : null;
            query = query.Where(x => x.Description.Contains(pattern) || x.Subscriber!.FullName.Contains(pattern)
                || (requestNumber.HasValue && x.RequestId == requestNumber.Value));
        }
        if (statusId.HasValue) query = query.Where(x => x.StatusId == statusId.Value);
        if (priorityId.HasValue) query = query.Where(x => x.PriorityId == priorityId.Value);

        RequestIndexViewModel model = new()
        {
            Requests = await query.Include(x => x.Subscriber).Include(x => x.Category)
                .Include(x => x.Priority).Include(x => x.Status).Include(x => x.District)
                .OrderByDescending(x => x.CreatedAt).ToListAsync(),
            Statuses = await _db.RequestStatuses.OrderBy(x => x.StatusId).ToListAsync(),
            Priorities = await _db.Priorities.OrderBy(x => x.PriorityId).ToListAsync(),
            Search = search,
            StatusId = statusId,
            PriorityId = priorityId
        };
        return View(model);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        if (!CanRegisterRequest() && !User.IsInRole("Абонент")) return Forbid();
        await LoadRequestLists();
        return View(new RequestFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(RequestFormViewModel model)
    {
        bool subscriberMode = User.IsInRole("Абонент");
        if (!subscriberMode && !CanRegisterRequest()) return Forbid();

        int userId = CurrentUserId();
        Subscriber? subscriber;
        if (subscriberMode)
            subscriber = await _db.Subscribers.FirstOrDefaultAsync(x => x.UserId == userId);
        else
            subscriber = model.SubscriberId.HasValue
                ? await _db.Subscribers.FirstOrDefaultAsync(x => x.SubscriberId == model.SubscriberId.Value)
                : null;

        if (subscriber == null)
            ModelState.AddModelError(nameof(model.SubscriberId), "Не найден профиль абонента. Проверьте привязку учётной записи.");

        bool validCatalogs = await _db.RequestCategories.AnyAsync(x => x.CategoryId == model.CategoryId)
            && await _db.Priorities.AnyAsync(x => x.PriorityId == model.PriorityId);
        if (!validCatalogs) ModelState.AddModelError(string.Empty, "Выберите существующие категорию и приоритет.");

        if (!ModelState.IsValid)
        {
            await LoadRequestLists();
            return View(model);
        }

        RequestStatus newStatus = await _db.RequestStatuses.FirstAsync(x => x.Name == "Новое");
        ServiceRequest request = new()
        {
            SubscriberId = subscriber!.SubscriberId,
            CreatedByUserId = userId,
            CategoryId = model.CategoryId,
            PriorityId = model.PriorityId,
            StatusId = newStatus.StatusId,
            DistrictId = subscriber.DistrictId,
            Description = model.Description.Trim(),
            Source = subscriberMode ? "Личный кабинет" : (model.Source == "Личный кабинет" ? "Личный кабинет" : "Телефон"),
            CreatedAt = DateTime.UtcNow
        };

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        _db.Requests.Add(request);
        await _db.SaveChangesAsync();
        _audit.AddRequestHistory(request.RequestId, userId, "Обращение зарегистрировано.", null, newStatus.StatusId);
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();

        TempData["Success"] = $"Обращение №{request.RequestId} зарегистрировано.";
        return RedirectToAction(nameof(Details), new { id = request.RequestId });
    }

    public async Task<IActionResult> Details(int id)
    {
        ServiceRequest? request = await LoadRequestDetails(id);
        if (request == null) return NotFound();
        if (!CanViewRequest(request)) return Forbid();

        ViewBag.Causes = await _db.FailureCauses.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Technicians = await _db.Employees.Include(x => x.User).ThenInclude(x => x!.Role)
            .Where(x => x.IsActive && x.User != null && x.User.IsActive && x.User.Role != null && x.User.Role.Name == "Технический специалист")
            .OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Equipment = await _db.NetworkEquipment.Include(x => x.EquipmentType).Where(x => x.IsActive)
            .OrderBy(x => x.Name).ToListAsync();
        ViewBag.CanDispatch = User.IsInRole("Администратор") || User.IsInRole("Диспетчер");
        bool assignedToCurrentUser = User.IsInRole("Технический специалист") && await IsAssignedToCurrentUserAsync(id);
        ViewBag.CanStartWork = assignedToCurrentUser && request.Status?.Name == "Назначено";
        ViewBag.CanWork = assignedToCurrentUser && request.Status?.Name == "В работе";
        ViewBag.Statuses = User.IsInRole("Технический специалист")
            ? await _db.RequestStatuses.Where(x => x.Name == "В работе").ToListAsync()
            : await _db.RequestStatuses.OrderBy(x => x.StatusId).ToListAsync();
        ViewBag.CanEdit = User.IsInRole("Администратор") || User.IsInRole("Диспетчер")
            || (User.IsInRole("Оператор технической поддержки") && (request.Status?.Name == "Новое" || request.Status?.Name == "На обработке"));
        return View(request);
    }

    [HttpGet]
    [Authorize(Roles = "Администратор,Диспетчер,Оператор технической поддержки")]
    public async Task<IActionResult> Edit(int id)
    {
        ServiceRequest? request = await _db.Requests.Include(x => x.Status)
            .FirstOrDefaultAsync(x => x.RequestId == id);
        if (request == null) return NotFound();
        if (request.Status?.Name == "Закрыто") return BadRequest("Закрытое обращение нельзя редактировать.");
        if (User.IsInRole("Оператор технической поддержки") && request.Status?.Name != "Новое" && request.Status?.Name != "На обработке")
            return Forbid();

        RequestEditViewModel model = new()
        {
            RequestId = request.RequestId,
            CategoryId = request.CategoryId,
            PriorityId = request.PriorityId,
            Description = request.Description,
            Categories = await _db.RequestCategories.OrderBy(x => x.Name).ToListAsync(),
            Priorities = await _db.Priorities.OrderBy(x => x.PriorityId).ToListAsync()
        };
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Администратор,Диспетчер,Оператор технической поддержки")]
    public async Task<IActionResult> Edit(RequestEditViewModel model)
    {
        ServiceRequest? request = await _db.Requests.Include(x => x.Status)
            .FirstOrDefaultAsync(x => x.RequestId == model.RequestId);
        if (request == null) return NotFound();
        if (request.Status?.Name == "Закрыто") return BadRequest("Закрытое обращение нельзя редактировать.");
        if (User.IsInRole("Оператор технической поддержки") && request.Status?.Name != "Новое" && request.Status?.Name != "На обработке")
            return Forbid();

        if (!await _db.RequestCategories.AnyAsync(x => x.CategoryId == model.CategoryId)
            || !await _db.Priorities.AnyAsync(x => x.PriorityId == model.PriorityId))
            ModelState.AddModelError(string.Empty, "Выберите существующие категорию и приоритет.");
        if (!ModelState.IsValid)
        {
            model.Categories = await _db.RequestCategories.OrderBy(x => x.Name).ToListAsync();
            model.Priorities = await _db.Priorities.OrderBy(x => x.PriorityId).ToListAsync();
            return View(model);
        }

        int userId = CurrentUserId();
        request.CategoryId = model.CategoryId;
        request.PriorityId = model.PriorityId;
        request.Description = model.Description.Trim();
        _audit.AddRequestHistory(request.RequestId, userId, "Изменены описание, категория или приоритет обращения.");
        await _db.SaveChangesAsync();
        TempData["Success"] = "Обращение обновлено.";
        return RedirectToAction(nameof(Details), new { id = request.RequestId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Администратор,Диспетчер")]
    public async Task<IActionResult> Assign(int requestId, int employeeId)
    {
        ServiceRequest? request = await _db.Requests.Include(x => x.Status).FirstOrDefaultAsync(x => x.RequestId == requestId);
        Employee? employee = await _db.Employees.Include(x => x.User).ThenInclude(x => x!.Role)
            .FirstOrDefaultAsync(x => x.EmployeeId == employeeId && x.IsActive);
        if (request == null || employee == null || employee.User == null || employee.User.Role == null) return NotFound();
        if (!employee.User.IsActive || employee.User.Role.Name != "Технический специалист")
        {
            TempData["Error"] = "Назначать можно только активных технических специалистов с учётной записью.";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        string currentStatus = request.Status?.Name ?? string.Empty;
        if (currentStatus == "Закрыто") return BadRequest("Закрытое обращение нельзя назначить.");
        if (currentStatus is not ("Новое" or "На обработке" or "Назначено" or "В работе"))
            return BadRequest("Неизвестный статус обращения.");
        if (await _db.RequestAssignments.AnyAsync(x => x.RequestId == requestId && x.EmployeeId == employeeId && x.CompletedAt == null))
        {
            TempData["Error"] = "Этот специалист уже назначен на обращение.";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        int userId = CurrentUserId();
        DateTime now = DateTime.UtcNow;
        RequestAssignment assignment = new()
        {
            RequestId = requestId,
            EmployeeId = employeeId,
            AssignedByUserId = userId,
            AssignedAt = now,
            AssignmentStatus = currentStatus == "В работе" ? "В работе" : "Назначено",
            StartedAt = currentStatus == "В работе" ? now : null
        };
        _db.RequestAssignments.Add(assignment);

        if (currentStatus == "Новое")
        {
            RequestStatus processing = await _db.RequestStatuses.FirstAsync(x => x.Name == "На обработке");
            int oldStatus = request.StatusId;
            request.StatusId = processing.StatusId;
            _audit.AddRequestHistory(requestId, userId, "Обращение передано на обработку диспетчеру.", oldStatus, processing.StatusId);
            await _db.SaveChangesAsync();
            currentStatus = "На обработке";
        }

        if (currentStatus == "На обработке")
        {
            RequestStatus assigned = await _db.RequestStatuses.FirstAsync(x => x.Name == "Назначено");
            int oldStatus = request.StatusId;
            request.StatusId = assigned.StatusId;
            _audit.AddRequestHistory(requestId, userId, $"Назначен специалист: {employee.FullName}.", oldStatus, assigned.StatusId);
        }
        else if (currentStatus == "В работе")
        {
            _audit.AddRequestHistory(requestId, userId, $"К выполняемому обращению дополнительно назначен специалист: {employee.FullName}. Начало работ зафиксировано.");
        }
        else
        {
            _audit.AddRequestHistory(requestId, userId, $"Дополнительно назначен специалист: {employee.FullName}.");
        }

        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Специалист назначен.";
        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Администратор,Диспетчер")]
    public async Task<IActionResult> Unassign(int assignmentId)
    {
        RequestAssignment? assignment = await _db.RequestAssignments
            .Include(x => x.Request).ThenInclude(x => x!.Status)
            .Include(x => x.Employee)
            .FirstOrDefaultAsync(x => x.AssignmentId == assignmentId);
        if (assignment == null || assignment.Request == null) return NotFound();
        if (assignment.Request.Status?.Name == "Закрыто") return BadRequest("Закрытое обращение нельзя переназначить.");
        if (assignment.CompletedAt.HasValue)
        {
            TempData["Error"] = "Это назначение уже завершено или снято.";
            return RedirectToAction(nameof(Details), new { id = assignment.RequestId });
        }

        await using Microsoft.EntityFrameworkCore.Storage.IDbContextTransaction transaction = await _db.Database.BeginTransactionAsync();
        assignment.CompletedAt = DateTime.UtcNow;
        assignment.AssignmentStatus = "Снято диспетчером";
        bool anotherActive = await _db.RequestAssignments.AnyAsync(x => x.RequestId == assignment.RequestId
            && x.AssignmentId != assignment.AssignmentId && x.CompletedAt == null);
        if (!anotherActive && assignment.Request.Status?.Name != "На обработке" && assignment.Request.Status?.Name != "Новое")
        {
            RequestStatus processing = await _db.RequestStatuses.FirstAsync(x => x.Name == "На обработке");
            int oldStatus = assignment.Request.StatusId;
            assignment.Request.StatusId = processing.StatusId;
            _audit.AddRequestHistory(assignment.RequestId, CurrentUserId(),
                $"Назначение специалиста {assignment.Employee?.FullName} снято; обращение возвращено на обработку.", oldStatus, processing.StatusId);
        }
        else
        {
            _audit.AddRequestHistory(assignment.RequestId, CurrentUserId(),
                $"Диспетчер снял назначение специалиста {assignment.Employee?.FullName}.");
        }
        await _db.SaveChangesAsync();
        await transaction.CommitAsync();
        TempData["Success"] = "Назначение снято. При необходимости можно назначить другого специалиста.";
        return RedirectToAction(nameof(Details), new { id = assignment.RequestId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Администратор,Диспетчер")]
    public async Task<IActionResult> AddEquipment(int requestId, int equipmentId, string? description)
    {
        ServiceRequest? request = await _db.Requests.FirstOrDefaultAsync(x => x.RequestId == requestId);
        NetworkEquipment? equipment = await _db.NetworkEquipment.FirstOrDefaultAsync(x => x.EquipmentId == equipmentId && x.IsActive);
        if (request == null || equipment == null) return NotFound();
        if (await _db.RequestStatuses.Where(x => x.StatusId == request.StatusId).AnyAsync(x => x.Name == "Закрыто"))
            return BadRequest("К закрытому обращению нельзя добавлять оборудование.");
        if (!await _db.RequestEquipment.AnyAsync(x => x.RequestId == requestId && x.EquipmentId == equipmentId))
        {
            _db.RequestEquipment.Add(new RequestEquipment { RequestId = requestId, EquipmentId = equipmentId, Description = description?.Trim() });
            _audit.AddRequestHistory(requestId, CurrentUserId(), $"К обращению привязано оборудование: {equipment.Name}.");
            await _db.SaveChangesAsync();
        }
        TempData["Success"] = "Оборудование связано с обращением.";
        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Администратор,Диспетчер,Оператор технической поддержки,Технический специалист")]
    public async Task<IActionResult> ChangeStatus(int requestId, int statusId)
    {
        ServiceRequest? request = await _db.Requests.Include(x => x.Status).FirstOrDefaultAsync(x => x.RequestId == requestId);
        RequestStatus? target = await _db.RequestStatuses.FindAsync(statusId);
        if (request == null || target == null || request.Status == null) return NotFound();

        if (User.IsInRole("Технический специалист") && !await IsAssignedToCurrentUserAsync(requestId)) return Forbid();
        string oldStatusName = request.Status.Name;
        if (!_workflow.CanTransition(oldStatusName, target.Name, CurrentRole()))
        {
            TempData["Error"] = "Такой переход статуса запрещён для вашей роли или текущего состояния обращения.";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        if (target.Name == "Назначено" || target.Name == "В работе")
        {
            bool hasActiveAssignment = await _db.RequestAssignments.AnyAsync(x => x.RequestId == requestId && x.CompletedAt == null);
            if (!hasActiveAssignment)
            {
                TempData["Error"] = "Сначала назначьте хотя бы одного активного технического специалиста.";
                return RedirectToAction(nameof(Details), new { id = requestId });
            }
        }
        if (target.Name == "Закрыто")
        {
            bool hasCompletedWork = await _db.RequestAssignments.AnyAsync(x => x.RequestId == requestId && x.AssignmentStatus == "Работа завершена");
            bool hasActiveAssignment = await _db.RequestAssignments.AnyAsync(x => x.RequestId == requestId && x.CompletedAt == null);
            if (string.IsNullOrWhiteSpace(request.Resolution) || !hasCompletedWork || hasActiveAssignment)
            {
                TempData["Error"] = "Для закрытия нужен зафиксированный результат работ и отсутствие активных назначений. Снятое назначение не считается выполненной работой.";
                return RedirectToAction(nameof(Details), new { id = requestId });
            }
        }

        int oldStatusId = request.StatusId;
        request.StatusId = target.StatusId;
        if (target.Name == "Закрыто") request.ClosedAt = DateTime.UtcNow;
        if (target.Name == "В работе")
        {
            int uid = CurrentUserId();
            Employee? currentEmployee = await _db.Employees.FirstOrDefaultAsync(x => x.UserId == uid);
            if (currentEmployee != null)
            {
                RequestAssignment? assignment = await _db.RequestAssignments.FirstOrDefaultAsync(x => x.RequestId == requestId && x.EmployeeId == currentEmployee.EmployeeId && x.CompletedAt == null);
                if (assignment != null)
                {
                    assignment.StartedAt ??= DateTime.UtcNow;
                    assignment.AssignmentStatus = "В работе";
                }
            }
        }
        _audit.AddRequestHistory(requestId, CurrentUserId(), $"Статус изменён: «{oldStatusName}» → «{target.Name}».", oldStatusId, target.StatusId);
        await _db.SaveChangesAsync();
        TempData["Success"] = "Статус обращения изменён.";
        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Roles = "Технический специалист")]
    public async Task<IActionResult> SaveWork(int requestId, int? causeId, string? workResult, bool completed)
    {
        ServiceRequest? request = await _db.Requests.Include(x => x.Status).FirstOrDefaultAsync(x => x.RequestId == requestId);
        if (request == null) return NotFound();
        int userId = CurrentUserId();
        Employee? employee = await _db.Employees.FirstOrDefaultAsync(x => x.UserId == userId && x.IsActive);
        if (employee == null) return Forbid();
        RequestAssignment? assignment = await _db.RequestAssignments.FirstOrDefaultAsync(x => x.RequestId == requestId && x.EmployeeId == employee.EmployeeId && x.CompletedAt == null);
        if (assignment == null) return Forbid();
        if (request.Status?.Name != "В работе")
        {
            TempData["Error"] = "Сначала переведите обращение в статус «В работе».";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        if (string.IsNullOrWhiteSpace(workResult) || workResult.Trim().Length < 5)
        {
            TempData["Error"] = "Укажите результат диагностики и выполненных работ (не менее 5 символов).";
            return RedirectToAction(nameof(Details), new { id = requestId });
        }
        if (causeId.HasValue && !await _db.FailureCauses.AnyAsync(x => x.CauseId == causeId.Value)) return BadRequest();

        assignment.StartedAt ??= DateTime.UtcNow;
        assignment.AssignmentStatus = "В работе";
        assignment.WorkResult = workResult.Trim();
        request.CauseId = causeId;
        request.Resolution = workResult.Trim();
        if (completed)
        {
            assignment.CompletedAt = DateTime.UtcNow;
            assignment.AssignmentStatus = "Работа завершена";
        }
        _audit.AddRequestHistory(requestId, userId, completed
            ? $"Специалист завершил работы. Результат: {workResult.Trim()}"
            : $"Обновлён результат диагностики: {workResult.Trim()}");
        await _db.SaveChangesAsync();
        TempData["Success"] = completed ? "Результат сохранён, назначение завершено. Обращение ожидает закрытия диспетчером." : "Результат работ сохранён.";
        return RedirectToAction(nameof(Details), new { id = requestId });
    }

    private void ApplyVisibilityFilter(ref IQueryable<ServiceRequest> query)
    {
        int userId = CurrentUserId();
        if (User.IsInRole("Абонент"))
            query = query.Where(x => x.Subscriber != null && x.Subscriber.UserId == userId);
        else if (User.IsInRole("Технический специалист"))
            query = query.Where(x => x.Assignments.Any(a => a.Employee != null && a.Employee.UserId == userId
                && a.AssignmentStatus != "Снято диспетчером"));
    }

    private bool CanViewRequest(ServiceRequest request)
    {
        if (User.IsInRole("Абонент")) return request.Subscriber?.UserId == CurrentUserId();
        if (User.IsInRole("Технический специалист"))
            return request.Assignments.Any(x => x.Employee?.UserId == CurrentUserId()
                && x.AssignmentStatus != "Снято диспетчером");
        return User.IsInRole("Администратор") || User.IsInRole("Диспетчер") || User.IsInRole("Оператор технической поддержки");
    }

    private async Task<bool> IsAssignedToCurrentUserAsync(int requestId)
    {
        int userId = CurrentUserId();
        return await _db.RequestAssignments.AnyAsync(x => x.RequestId == requestId && x.CompletedAt == null && x.Employee != null && x.Employee.UserId == userId);
    }

    private async Task<ServiceRequest?> LoadRequestDetails(int id)
    {
        return await _db.Requests
            .Include(x => x.Subscriber).Include(x => x.Category).Include(x => x.Priority)
            .Include(x => x.Status).Include(x => x.District).Include(x => x.Cause)
            .Include(x => x.CreatedByUser)
            .Include(x => x.Assignments).ThenInclude(x => x.Employee).ThenInclude(x => x!.User)
            .Include(x => x.EquipmentLinks).ThenInclude(x => x.Equipment).ThenInclude(x => x!.EquipmentType)
            .Include(x => x.History).ThenInclude(x => x.User)
            .Include(x => x.History).ThenInclude(x => x.OldStatus)
            .Include(x => x.History).ThenInclude(x => x.NewStatus)
            .FirstOrDefaultAsync(x => x.RequestId == id);
    }

    private async Task LoadRequestLists()
    {
        ViewBag.Subscribers = await _db.Subscribers.OrderBy(x => x.FullName).ToListAsync();
        ViewBag.Categories = await _db.RequestCategories.OrderBy(x => x.Name).ToListAsync();
        ViewBag.Priorities = await _db.Priorities.OrderBy(x => x.PriorityId).ToListAsync();
    }

    private bool CanRegisterRequest() => User.IsInRole("Администратор") || User.IsInRole("Оператор технической поддержки") || User.IsInRole("Диспетчер");
    private int CurrentUserId() => int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
    private string CurrentRole() => User.FindFirstValue(ClaimTypes.Role) ?? string.Empty;
}
