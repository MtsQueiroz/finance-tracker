using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Features.Reports;

public sealed record CashFlowPoint(DateOnly From, DateOnly To, decimal Income, decimal Expense);

internal sealed record DatedTotal(DateOnly Date, TransactionKind Kind, decimal Total);

internal static class CashFlowSeries
{
    private const int DaysInWeek = 7;
    private const int MaximumDailyRange = 70;
    private const int MaximumMonthBuckets = 12;

    public static bool UsesDailyData(DateOnly from, DateOnly to) => DayCount(from, to) <= MaximumDailyRange;

    public static IReadOnlyList<CashFlowPoint> Build(DateOnly from, DateOnly to, IEnumerable<DatedTotal> totals)
    {
        var dailyData = UsesDailyData(from, to);
        var step = dailyData
            ? (DayCount(from, to) <= 10 ? 1 : DaysInWeek)
            : (MonthsBetween(from, to) + MaximumMonthBuckets) / MaximumMonthBuckets;
        var grouped = totals.ToLookup(total => dailyData
            ? (total.Date.DayNumber - from.DayNumber) / step
            : MonthsBetween(from, total.Date) / step);

        var points = new List<CashFlowPoint>();
        var start = dailyData ? from : new DateOnly(from.Year, from.Month, 1);
        for (var index = 0; start <= to; index++)
        {
            var next = dailyData ? start.AddDays(step) : start.AddMonths(step);
            var end = next.AddDays(-1);
            var group = grouped[index];
            points.Add(new CashFlowPoint(start < from ? from : start, end > to ? to : end,
                group.Where(total => total.Kind == TransactionKind.Income).Sum(total => total.Total),
                group.Where(total => total.Kind == TransactionKind.Expense).Sum(total => total.Total)));
            start = next;
        }

        return points;
    }

    private static int DayCount(DateOnly from, DateOnly to) => to.DayNumber - from.DayNumber + 1;

    private static int MonthsBetween(DateOnly from, DateOnly to) =>
        (to.Year - from.Year) * 12 + to.Month - from.Month;
}
