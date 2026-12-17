using System.Globalization;
using FinanceTracker.Api.Domain;

namespace FinanceTracker.Tests;

public sealed class FinanceRulesTests
{
    [Theory]
    [InlineData("0.01", true)]
    [InlineData("9.990", true)]
    [InlineData("999999999.99", true)]
    [InlineData("0", false)]
    [InlineData("-1.20", false)]
    [InlineData("0.001", false)]
    [InlineData("1000000000.00", false)]
    public void AmountsMustBePositiveAndFitDatabasePrecision(string value, bool expected)
    {
        Assert.Equal(expected, FinanceRules.IsValidAmount(decimal.Parse(value, CultureInfo.InvariantCulture)));
    }

    [Theory]
    [InlineData(1900, 1, 1, true)]
    [InlineData(2024, 2, 29, true)]
    [InlineData(2100, 12, 31, true)]
    [InlineData(1899, 12, 31, false)]
    [InlineData(2101, 1, 1, false)]
    public void DatesUseCalendarBoundaries(int year, int month, int day, bool expected)
    {
        Assert.Equal(expected, FinanceRules.IsValidDate(new DateOnly(year, month, day)));
    }

    [Fact]
    public void BudgetMonthMustBeginOnTheFirstDay()
    {
        Assert.True(FinanceRules.IsValidMonth(new DateOnly(2024, 2, 1)));
        Assert.False(FinanceRules.IsValidMonth(new DateOnly(2024, 2, 29)));
        Assert.False(FinanceRules.IsValidMonth(new DateOnly(2101, 1, 1)));
    }

    [Fact]
    public void FinancialResultsKeepCentPrecisionAndAllowOverspending()
    {
        Assert.Equal(-0.10m, FinanceRules.Balance(10.20m, 10.30m));
        Assert.Equal(0m, FinanceRules.BudgetUsagePercentage(0m, 100m));
        Assert.Equal(33.33m, FinanceRules.BudgetUsagePercentage(1m, 3m));
        Assert.Equal(0.13m, FinanceRules.BudgetUsagePercentage(0.125m, 100m));
        Assert.Equal(125m, FinanceRules.BudgetUsagePercentage(125m, 100m));
    }
}
