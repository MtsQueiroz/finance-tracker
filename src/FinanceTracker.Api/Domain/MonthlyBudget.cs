namespace FinanceTracker.Api.Domain;

public sealed class MonthlyBudget
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public TransactionKind Kind { get; private set; } = TransactionKind.Expense;
    public DateOnly Month { get; set; }
    public decimal Limit { get; set; }
}
