using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Features.Transactions;

internal static class TransactionDates
{
    public static IQueryable<FinancialTransaction> WithDates(
        this IQueryable<FinancialTransaction> transactions, Guid userId, DateOnly? from, DateOnly? to)
    {
        var query = transactions.Where(transaction => transaction.UserId == userId);
        if (from is { } start)
        {
            query = query.Where(transaction => transaction.Date >= start);
        }

        if (to is { } end)
        {
            query = query.Where(transaction => transaction.Date <= end);
        }

        return query;
    }
}
