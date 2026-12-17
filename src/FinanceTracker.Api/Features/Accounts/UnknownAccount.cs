using System.Security.Cryptography;
using FinanceTracker.Api.Domain;
using Microsoft.AspNetCore.Identity;

namespace FinanceTracker.Api.Features.Accounts;

public sealed class UnknownAccount
{
    public UnknownAccount(IPasswordHasher<UserAccount> passwordHasher)
    {
        User = new UserAccount
        {
            DisplayName = string.Empty,
            Email = string.Empty,
            NormalizedEmail = string.Empty
        };
        User.PasswordHash = passwordHasher.HashPassword(User, Convert.ToHexString(RandomNumberGenerator.GetBytes(32)));
    }

    public UserAccount User { get; }
}
