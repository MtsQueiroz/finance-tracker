using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Categories;
using FinanceTracker.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Transactions;

public sealed class TransactionService(FinanceDbContext database, CategoryService categories)
{
    public Task<PageResult<TransactionResponse>> ListAsync(
        Guid userId, TransactionQuery filters, CancellationToken cancellationToken)
    {
        FinanceValidation.ValidatePeriod(filters.From, filters.To);
        var query = database.Transactions.AsNoTracking().WithDates(userId, filters.From, filters.To);

        if (filters.Kind is { } kind)
        {
            query = query.Where(transaction => transaction.Kind == kind);
        }

        if (filters.CategoryId is { } categoryId)
        {
            query = query.Where(transaction => transaction.CategoryId == categoryId);
        }

        return query.OrderByDescending(transaction => transaction.Date).ThenByDescending(transaction => transaction.Id)
            .Select(transaction => new TransactionResponse(transaction.Id, transaction.CategoryId,
                transaction.Category.Name, transaction.Kind, transaction.Date, transaction.Amount, transaction.Description))
            .ToPageAsync(filters, cancellationToken);
    }

    public async Task<TransactionResponse> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        ToResponse(await FindAsync(userId, id, cancellationToken));

    public async Task<TransactionResponse> CreateAsync(
        Guid userId, SaveTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = new FinancialTransaction { UserId = userId };
        await ApplyAsync(transaction, request, cancellationToken);
        database.Transactions.Add(transaction);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(transaction);
    }

    public async Task<TransactionResponse> UpdateAsync(
        Guid userId, Guid id, SaveTransactionRequest request, CancellationToken cancellationToken)
    {
        var transaction = await FindAsync(userId, id, cancellationToken);
        await ApplyAsync(transaction, request, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(transaction);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        database.Transactions.Remove(await FindAsync(userId, id, cancellationToken));
        await database.SaveChangesAsync(cancellationToken);
    }

    private async Task ApplyAsync(
        FinancialTransaction transaction, SaveTransactionRequest request, CancellationToken cancellationToken)
    {
        FinanceValidation.ValidateAmount(request.Amount, "amount");
        FinanceValidation.ValidateDate(request.Date, "date");
        var category = await categories.RequireForKindAsync(
            transaction.UserId, request.CategoryId, request.Kind, cancellationToken);
        transaction.Category = category;
        transaction.CategoryId = category.Id;
        transaction.Kind = category.Kind;
        transaction.Amount = request.Amount;
        transaction.Date = request.Date;
        transaction.Description = string.IsNullOrWhiteSpace(request.Description) ? null : request.Description.Trim();
    }

    private async Task<FinancialTransaction> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await database.Transactions.Include(transaction => transaction.Category)
            .SingleOrDefaultAsync(transaction => transaction.UserId == userId && transaction.Id == id, cancellationToken)
        ?? throw ApiException.NotFound("transaction");

    private static TransactionResponse ToResponse(FinancialTransaction transaction) =>
        new(transaction.Id, transaction.CategoryId, transaction.Category.Name, transaction.Kind,
            transaction.Date, transaction.Amount, transaction.Description);
}
