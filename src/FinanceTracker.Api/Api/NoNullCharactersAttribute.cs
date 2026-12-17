using System.ComponentModel.DataAnnotations;

namespace FinanceTracker.Api.Api;

// PostgreSQL text fields cannot store a zero byte.
[AttributeUsage(AttributeTargets.Property | AttributeTargets.Parameter)]
internal sealed class NoNullCharactersAttribute : ValidationAttribute
{
    public NoNullCharactersAttribute() : base("The {0} field contains a null character.") { }

    public override bool IsValid(object? value) => value is null || value is string text && !text.Contains('\0');
}
