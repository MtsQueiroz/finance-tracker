using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Categories;
using FinanceTracker.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Budgets;

public sealed class BudgetService(FinanceDbContext database, CategoryService categories)
{
    public async Task<PageResult<BudgetResponse>> ListAsync(
        Guid userId, BudgetQuery filters, CancellationToken cancellationToken)
    {
        var month = filters.Month!.Value;
        FinanceValidation.ValidateMonth(month);
        var entries = await WithSpending(database.Budgets.AsNoTracking()
                .Where(budget => budget.UserId == userId && budget.Month == month)
                .OrderBy(budget => budget.Category.NormalizedName).ThenBy(budget => budget.Id))
            .ToPageAsync(filters, cancellationToken);

        return new PageResult<BudgetResponse>(
            entries.Items.Select(entry => ToResponse(entry.Budget, entry.Spent)).ToArray(),
            entries.Page, entries.PageSize, entries.TotalCount);
    }

    public async Task<BudgetResponse> GetAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        var entry = await WithSpending(database.Budgets.AsNoTracking()
                .Where(budget => budget.UserId == userId && budget.Id == id))
            .SingleOrDefaultAsync(cancellationToken) ?? throw ApiException.NotFound("budget");
        return ToResponse(entry.Budget, entry.Spent);
    }

    public async Task<BudgetResponse> CreateAsync(
        Guid userId, SaveBudgetRequest request, CancellationToken cancellationToken)
    {
        var budget = new MonthlyBudget { UserId = userId };
        await ApplyAsync(budget, request, cancellationToken);
        database.Budgets.Add(budget);
        await database.SaveChangesAsync(cancellationToken);
        return await GetAsync(userId, budget.Id, cancellationToken);
    }

    public async Task<BudgetResponse> UpdateAsync(
        Guid userId, Guid id, SaveBudgetRequest request, CancellationToken cancellationToken)
    {
        var budget = await FindAsync(userId, id, cancellationToken);
        await ApplyAsync(budget, request, cancellationToken);
        await database.SaveChangesAsync(cancellationToken);
        return await GetAsync(userId, budget.Id, cancellationToken);
    }

    public async Task DeleteAsync(Guid userId, Guid id, CancellationToken cancellationToken)
    {
        database.Budgets.Remove(await FindAsync(userId, id, cancellationToken));
        await database.SaveChangesAsync(cancellationToken);
    }

    private IQueryable<BudgetSpending> WithSpending(IQueryable<MonthlyBudget> budgets) =>
        budgets.Include(budget => budget.Category).Select(budget => new BudgetSpending(budget,
            database.Transactions.Where(transaction => transaction.UserId == budget.UserId
                && transaction.CategoryId == budget.CategoryId
                && transaction.Kind == TransactionKind.Expense
                && transaction.Date >= budget.Month
                && transaction.Date < budget.Month.AddMonths(1))
                .Sum(transaction => transaction.Amount)));

    private async Task ApplyAsync(MonthlyBudget budget, SaveBudgetRequest request, CancellationToken cancellationToken)
    {
        FinanceValidation.ValidateAmount(request.Limit, "limit");
        FinanceValidation.ValidateMonth(request.Month);
        var category = await categories.RequireForKindAsync(
            budget.UserId, request.CategoryId, TransactionKind.Expense, cancellationToken);
        budget.Category = category;
        budget.CategoryId = category.Id;
        budget.Month = request.Month;
        budget.Limit = request.Limit;
    }

    private async Task<MonthlyBudget> FindAsync(Guid userId, Guid id, CancellationToken cancellationToken) =>
        await database.Budgets.SingleOrDefaultAsync(budget => budget.UserId == userId && budget.Id == id, cancellationToken)
        ?? throw ApiException.NotFound("budget");

    private static BudgetResponse ToResponse(MonthlyBudget budget, decimal spent) =>
        new(budget.Id, budget.CategoryId, budget.Category.Name, budget.Month, budget.Limit, spent,
            budget.Limit - spent, FinanceRules.BudgetUsagePercentage(spent, budget.Limit));

    private sealed record BudgetSpending(MonthlyBudget Budget, decimal Spent);
}
