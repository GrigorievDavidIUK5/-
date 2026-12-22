namespace NetIncident.Services;

public sealed class RequestWorkflowService
{
    private static readonly Dictionary<string, string[]> AllowedTransitions = new(StringComparer.Ordinal)
    {
        ["Новое"] = new[] { "На обработке" },
        ["На обработке"] = new[] { "Назначено" },
        ["Назначено"] = new[] { "В работе", "На обработке" },
        ["В работе"] = new[] { "Закрыто", "Назначено" },
        ["Закрыто"] = Array.Empty<string>()
    };

    public bool CanTransition(string currentStatus, string targetStatus, string role)
    {
        if (!AllowedTransitions.TryGetValue(currentStatus, out string[]? possible) || !possible.Contains(targetStatus))
            return false;

        if (role == "Технический специалист")
            return currentStatus == "Назначено" && targetStatus == "В работе";
        if (role == "Оператор технической поддержки")
            return currentStatus == "Новое" && targetStatus == "На обработке";
        return role == "Администратор" || role == "Диспетчер";
    }

    public bool IsClosed(string statusName) => statusName == "Закрыто";
}
