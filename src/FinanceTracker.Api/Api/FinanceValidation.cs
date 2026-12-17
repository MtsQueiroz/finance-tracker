using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Api;

internal static class FinanceValidation
{
    public static void ValidateAmount(decimal amount, string field)
    {
        if (!FinanceRules.IsValidAmount(amount))
        {
            throw ApiException.Invalid(field, "Enter a positive amount up to 999999999.99 with at most two decimal places.");
        }
    }

    public static void ValidateDate(DateOnly date, string field)
    {
        if (!FinanceRules.IsValidDate(date))
        {
            throw ApiException.Invalid(field, "Enter a date between 1900-01-01 and 2100-12-31.");
        }
    }

    public static void ValidateMonth(DateOnly month)
    {
        if (!FinanceRules.IsValidMonth(month))
        {
            throw ApiException.Invalid("month", "Enter the first day of a month between 1900 and 2100.");
        }
    }

    public static void ValidatePeriod(DateOnly? from, DateOnly? to)
    {
        if (from is { } start)
        {
            ValidateDate(start, "from");
        }

        if (to is { } end)
        {
            ValidateDate(end, "to");
        }

        if (from > to)
        {
            throw ApiException.Invalid("to", "The end date must be on or after the start date.");
        }
    }
}
