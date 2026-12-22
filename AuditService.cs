using NetIncident.Data;
using NetIncident.Models;

namespace NetIncident.Services;

public sealed class AuditService
{
    private readonly AppDbContext _db;

    public AuditService(AppDbContext db)
    {
        _db = db;
    }

    public void AddRequestHistory(int requestId, int userId, string description, int? oldStatusId = null, int? newStatusId = null)
    {
        _db.RequestHistory.Add(new RequestHistory
        {
            RequestId = requestId,
            UserId = userId,
            OldStatusId = oldStatusId,
            NewStatusId = newStatusId,
            ActionDescription = description,
            CreatedAt = DateTime.UtcNow
        });
    }
}
