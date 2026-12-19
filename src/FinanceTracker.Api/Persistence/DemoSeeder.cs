using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Accounts;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace FinanceTracker.Api.Persistence;

internal sealed class DemoSeeder(
    FinanceDbContext database, IConfiguration configuration, IPasswordHasher<UserAccount> passwordHasher, TimeProvider clock)
{
    public const string Email = "demo@financetracker.example";

    public async Task SeedAsync(CancellationToken cancellationToken)
    {
        var password = configuration["Demo:Password"];
        if (string.IsNullOrWhiteSpace(password) || password.Length is < 12 or > 128)
        {
            throw new InvalidOperationException("Set Demo:Password to a local demonstration password of 12 to 128 characters.");
        }

        var normalizedEmail = AccountService.NormalizeEmail(Email);
        if (await database.Users.AnyAsync(user => user.NormalizedEmail == normalizedEmail, cancellationToken))
        {
            return;
        }

        var now = clock.GetUtcNow();
        var user = new UserAccount
        {
            DisplayName = "Conta de demonstração",
            Email = Email,
            NormalizedEmail = normalizedEmail,
            CreatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);
        database.Users.Add(user);

        DemoData.AddTo(database, user);

        try
        {
            await database.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (exception.InnerException is PostgresException
        {
            SqlState: PostgresErrorCodes.UniqueViolation,
            ConstraintName: "ux_users_email"
        })
        {
            // Another instance seeded the account while this one was starting.
        }
    }
}
