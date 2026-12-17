namespace FinanceTracker.Api.Domain;

public sealed class FinancialTransaction
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public Guid CategoryId { get; set; }
    public Category Category { get; set; } = null!;
    public TransactionKind Kind { get; set; }
    public decimal Amount { get; set; }
    public DateOnly Date { get; set; }
    public string? Description { get; set; }
}
