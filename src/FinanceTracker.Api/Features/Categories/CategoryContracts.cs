using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Features.Categories;

public sealed class CategoryQuery : PageQuery
{
    [EnumDataType(typeof(TransactionKind))]
    public TransactionKind? Kind { get; init; }
}

public sealed class CreateCategoryRequest
{
    [Required, StringLength(64), NoNullCharacters]
    public required string Name { get; init; }

    [EnumDataType(typeof(TransactionKind))]
    public required TransactionKind Kind { get; init; }
}

public sealed class RenameCategoryRequest
{
    [Required, StringLength(64), NoNullCharacters]
    public required string Name { get; init; }
}

public sealed record CategoryResponse(Guid Id, string Name, TransactionKind Kind);
