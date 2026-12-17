using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Categories;

public sealed class CategoryService(FinanceDbContext database)
{
    public Task<PageResult<CategoryResponse>> ListAsync(
        Guid userId, CategoryQuery filters, CancellationToken cancellationToken)
    {
        var query = database.Categories.AsNoTracking().Where(category => category.UserId == userId);
        if (filters.Kind is { } kind)
        {
            query = query.Where(category => category.Kind == kind);
        }

        return query.OrderBy(category => category.NormalizedName).ThenBy(category => category.Id)
            .Select(category => new CategoryResponse(category.Id, category.Name, category.Kind))
            .ToPageAsync(filters, cancellationToken);
    }

    public async Task<CategoryResponse> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        ToResponse(await FindAsync(userId, id, cancellationToken));

    public async Task<CategoryResponse> CreateAsync(
        Guid userId, CreateCategoryRequest request, CancellationToken cancellationToken)
    {
        var name = request.Name.Trim();
        var category = new Category
        {
            UserId = userId,
            Name = name,
            NormalizedName = name.ToUpperInvariant(),
            Kind = request.Kind
        };
        database.Categories.Add(category);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task<CategoryResponse> RenameAsync(
        Guid userId, Guid id, RenameCategoryRequest request, CancellationToken cancellationToken)
    {
        var category = await FindAsync(userId, id, cancellationToken);
        category.Name = request.Name.Trim();
        category.NormalizedName = category.Name.ToUpperInvariant();
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(category);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        database.Categories.Remove(await FindAsync(userId, id, cancellationToken));
        await database.SaveChangesAsync(cancellationToken);
    }

    internal async Task<Category> RequireForKindAsync(
        Guid userId, Guid categoryId, TransactionKind kind, CancellationToken cancellationToken)
    {
        var category = await FindAsync(userId, categoryId, cancellationToken);
        if (category.Kind != kind)
        {
            throw ApiException.Invalid("categoryId", $"Choose a category of type {kind}.");
        }

        return category;
    }

    private async Task<Category> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await database.Categories.SingleOrDefaultAsync(
            category => category.UserId == userId && category.Id == id, cancellationToken)
        ?? throw ApiException.NotFound("category");

    private static CategoryResponse ToResponse(Category category) => new(category.Id, category.Name, category.Kind);
}
