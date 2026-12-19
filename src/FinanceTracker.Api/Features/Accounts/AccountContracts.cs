using System.ComponentModel.DataAnnotations;
using FinanceTracker.Api.Api;

namespace FinanceTracker.Api.Features.Accounts;

public sealed class RegisterRequest
{
    [Required, StringLength(80), NoNullCharacters]
    public required string DisplayName { get; init; }

    [Required, EmailAddress, StringLength(254), NoNullCharacters]
    public required string Email { get; init; }

    [Required, StringLength(128, MinimumLength = 12), DataType(DataType.Password)]
    public required string Password { get; init; }
}

public sealed class LoginRequest
{
    [Required, EmailAddress, StringLength(254), NoNullCharacters]
    public required string Email { get; init; }

    [Required, StringLength(128), DataType(DataType.Password)]
    public required string Password { get; init; }
}

public sealed class UpdateProfileRequest
{
    [Required, StringLength(80), NoNullCharacters]
    public required string DisplayName { get; init; }

    [Required, EmailAddress, StringLength(254), NoNullCharacters]
    public required string Email { get; init; }

    [Required, StringLength(128), DataType(DataType.Password)]
    public required string CurrentPassword { get; init; }
}

public sealed class ChangePasswordRequest
{
    [Required, StringLength(128), DataType(DataType.Password)]
    public required string CurrentPassword { get; init; }

    [Required, StringLength(128, MinimumLength = 12), DataType(DataType.Password)]
    public required string NewPassword { get; init; }
}

public sealed class DeleteAccountRequest
{
    [Required, StringLength(128), DataType(DataType.Password)]
    public required string CurrentPassword { get; init; }
}

public sealed record UserResponse(Guid Id, string DisplayName, string Email, DateTimeOffset CreatedAt, bool IsGuest);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserResponse User);
