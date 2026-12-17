using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Api;

namespace FinanceTracker.Api.Features.Budgets;

public sealed class BudgetQuery : PageQuery
{
    [Required]
    public DateOnly? Month { get; init; }
}

public sealed class SaveBudgetRequest
{
    public required Guid CategoryId { get; init; }
    public required DateOnly Month { get; init; }
    public required decimal Limit { get; init; }
}

public sealed record BudgetResponse(
    Guid Id, Guid CategoryId, string CategoryName, DateOnly Month, decimal Limit, decimal Spent,
    decimal Remaining, decimal UsedPercentage);
