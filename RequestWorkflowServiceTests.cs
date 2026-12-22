using NetIncident.Services;
using Xunit;

namespace NetIncident.Tests;

public sealed class RequestWorkflowServiceTests
{
    private readonly RequestWorkflowService _workflow = new();

    [Theory]
    [InlineData("Новое", "На обработке", "Оператор технической поддержки", true)]
    [InlineData("На обработке", "Назначено", "Диспетчер", true)]
    [InlineData("Назначено", "В работе", "Технический специалист", true)]
    [InlineData("В работе", "Закрыто", "Диспетчер", true)]
    [InlineData("Назначено", "На обработке", "Диспетчер", true)]
    public void AllowsExpectedTransitions(string oldStatus, string newStatus, string role, bool expected)
    {
        Assert.Equal(expected, _workflow.CanTransition(oldStatus, newStatus, role));
    }

    [Theory]
    [InlineData("Новое", "В работе", "Технический специалист")]
    [InlineData("Назначено", "Закрыто", "Технический специалист")]
    [InlineData("В работе", "Закрыто", "Оператор технической поддержки")]
    [InlineData("Закрыто", "В работе", "Администратор")]
    [InlineData("На обработке", "Закрыто", "Диспетчер")]
    public void RejectsInvalidTransitions(string oldStatus, string newStatus, string role)
    {
        Assert.False(_workflow.CanTransition(oldStatus, newStatus, role));
    }

    [Fact]
    public void ClosedStatusIsTerminal()
    {
        Assert.True(_workflow.IsClosed("Закрыто"));
        Assert.False(_workflow.IsClosed("В работе"));
    }
}
