namespace FinanceTracker.Api.Domain;

public sealed class Category
{
    public Guid Id { get; init; } = Guid.NewGuid();
    public Guid UserId { get; init; }
    public TransactionKind Kind { get; init; }
    public required string Name { get; set; }
    public required string NormalizedName { get; set; }
}
