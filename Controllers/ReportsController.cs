using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using NetIncident.Data;
using NetIncident.ViewModels;

namespace NetIncident.Controllers;

[Authorize(Roles = "Администратор,Диспетчер,Оператор технической поддержки")]
public sealed class ReportsController : Controller
{
    private readonly AppDbContext _db;
    public ReportsController(AppDbContext db) => _db = db;

    public async Task<IActionResult> Index()
    {
        ReportViewModel model = new()
        {
            TotalRequests = await _db.Requests.CountAsync(),
            OpenRequests = await _db.Requests.CountAsync(x => x.Status != null && x.Status.Name != "Закрыто"),
            ClosedRequests = await _db.Requests.CountAsync(x => x.Status != null && x.Status.Name == "Закрыто"),
            ActiveEmployees = await _db.Employees.CountAsync(x => x.IsActive),
            ByStatus = await _db.Requests.GroupBy(x => x.Status!.Name).Select(x => new ReportRow { Name = x.Key, Count = x.Count() }).OrderByDescending(x => x.Count).ToListAsync(),
            ByPriority = await _db.Requests.GroupBy(x => x.Priority!.Name).Select(x => new ReportRow { Name = x.Key, Count = x.Count() }).OrderByDescending(x => x.Count).ToListAsync(),
            ByCategory = await _db.Requests.GroupBy(x => x.Category!.Name).Select(x => new ReportRow { Name = x.Key, Count = x.Count() }).OrderByDescending(x => x.Count).ToListAsync(),
            ByDistrict = await _db.Requests.GroupBy(x => x.District!.Name).Select(x => new ReportRow { Name = x.Key, Count = x.Count() }).OrderByDescending(x => x.Count).ToListAsync()
        };
        return View(model);
    }
}
