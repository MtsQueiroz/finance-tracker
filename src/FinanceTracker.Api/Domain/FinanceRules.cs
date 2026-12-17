namespace FinanceTracker.Api.Domain;

public static class FinanceRules
{
    public const decimal MaximumAmount = 999_999_999.99m;
    public static readonly DateOnly EarliestDate = new(1900, 1, 1);
    public static readonly DateOnly LatestDate = new(2100, 12, 31);

    public static bool IsValidAmount(decimal amount) =>
        amount > 0 && amount <= MaximumAmount && decimal.Round(amount, 2) == amount;

    public static bool IsValidDate(DateOnly date) => date >= EarliestDate && date <= LatestDate;

    public static bool IsValidMonth(DateOnly month) => IsValidDate(month) && month.Day == 1;

    public static decimal Balance(decimal income, decimal expense) => income - expense;

    public static decimal BudgetUsagePercentage(decimal spending, decimal limit) =>
        decimal.Round(spending / limit * 100, 2, MidpointRounding.AwayFromZero);
}
