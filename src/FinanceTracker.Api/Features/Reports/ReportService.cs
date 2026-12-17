using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Transactions;
using FinanceTracker.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Reports;

public sealed record CategoryTotal(Guid CategoryId, string CategoryName, TransactionKind Kind, decimal Total);

public sealed record SummaryResponse(
    DateOnly From, DateOnly To, decimal Income, decimal Expense, decimal Balance,
    IReadOnlyList<CategoryTotal> Categories, IReadOnlyList<CashFlowPoint> CashFlow);

public sealed class ReportService(FinanceDbContext database)
{
    public async Task<SummaryResponse> SummarizeAsync(
        Guid userId, DateOnly from, DateOnly to, CancellationToken cancellationToken)
    {
        FinanceValidation.ValidatePeriod(from, to);
        var dailyData = CashFlowSeries.UsesDailyData(from, to);
        var rows = await database.Transactions.AsNoTracking().WithDates(userId, from, to)
            .GroupBy(transaction => new
            {
                transaction.CategoryId,
                transaction.Category.Name,
                transaction.Kind,
                transaction.Date.Year,
                transaction.Date.Month,
                Day = dailyData ? transaction.Date.Day : 1
            })
            .Select(group => new
            {
                group.Key.CategoryId,
                group.Key.Name,
                group.Key.Kind,
                group.Key.Year,
                group.Key.Month,
                group.Key.Day,
                Total = group.Sum(transaction => transaction.Amount)
            })
            .ToListAsync(cancellationToken);

        var breakdown = rows.GroupBy(row => new { row.CategoryId, row.Name, row.Kind })
            .Select(group => new CategoryTotal(group.Key.CategoryId, group.Key.Name, group.Key.Kind, group.Sum(row => row.Total)))
            .OrderBy(category => category.Kind).ThenByDescending(category => category.Total)
            .ThenBy(category => category.CategoryName, StringComparer.Ordinal).ThenBy(category => category.CategoryId)
            .ToArray();
        var cashFlow = CashFlowSeries.Build(from, to, rows.Select(row =>
            new DatedTotal(new DateOnly(row.Year, row.Month, row.Day), row.Kind, row.Total)));
        var income = cashFlow.Sum(point => point.Income);
        var expense = cashFlow.Sum(point => point.Expense);
        return new SummaryResponse(from, to, income, expense, FinanceRules.Balance(income, expense), breakdown, cashFlow);
    }
}
