using FinOpsCore.Domain.Entities;

namespace FinOpsCore.Application.Abstractions;

public interface IAlertNotifier
{
    Task NotifyAsync(BudgetAlert alert, CancellationToken ct);
}
