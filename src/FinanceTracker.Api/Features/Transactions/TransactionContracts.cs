using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Features.Transactions;

public sealed class TransactionQuery : PageQuery
{
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
    public Guid? CategoryId { get; init; }

    [EnumDataType(typeof(TransactionKind))]
    public TransactionKind? Kind { get; init; }
}

public sealed class SaveTransactionRequest
{
    public required Guid CategoryId { get; init; }

    [EnumDataType(typeof(TransactionKind))]
    public required TransactionKind Kind { get; init; }

    public required DateOnly Date { get; init; }
    public required decimal Amount { get; init; }

    [StringLength(200), NoNullCharacters]
    public string? Description { get; init; }
}

public sealed record TransactionResponse(
    Guid Id, Guid CategoryId, string CategoryName, TransactionKind Kind,
    DateOnly Date, decimal Amount, string? Description);
