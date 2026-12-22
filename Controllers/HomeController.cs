using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize]
public sealed class HomeController : Controller
{
    private readonly AppDbContext _db;
    public HomeController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        int userId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        IQueryable<Models.ServiceRequest> requests = _db.Requests;

        if (User.IsInRole("Абонент"))
            requests = requests.Where(x => x.Subscriber != null && x.Subscriber.UserId == userId);
        else if (User.IsInRole("Технический специалист"))
            requests = requests.Where(x => x.Assignments.Any(a => a.Employee != null && a.Employee.UserId == userId
                && a.AssignmentStatus != "Снято диспетчером"));

        ViewBag.RequestCount = await requests.CountAsync();
        ViewBag.OpenCount = await requests.CountAsync(x => x.Status != null && x.Status.Name != "Закрыто");
        ViewBag.ClosedCount = await requests.CountAsync(x => x.Status != null && x.Status.Name == "Закрыто");
        ViewBag.EmployeeCount = await _db.Employees.CountAsync(x => x.IsActive);
        ViewBag.SubscriberCount = User.IsInRole("Абонент") ? 1 : await _db.Subscribers.CountAsync();
        ViewBag.RecentRequests = await requests
            .Include(x => x.Subscriber).Include(x => x.Status).Include(x => x.Priority)
            .OrderByDescending(x => x.CreatedAt).Take(8).ToListAsync();
        ViewBag.CanManage = User.IsInRole("Администратор") || User.IsInRole("Диспетчер");
        return View();
    }

    [AllowAnonymous]
    public IActionResult Error() => View();
}
