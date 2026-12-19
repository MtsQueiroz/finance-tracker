using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Accounts;

public sealed class DemoSessionService(FinanceDbContext database, JwtSettings jwt, TimeProvider clock)
{
    public async Task<LoginResponse> StartAsync(CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        // Reclaim abandoned sessions on demand so an idle instance can sleep.
        await database.Users.Where(user => user.DemoExpiresAt <= now).ExecuteDeleteAsync(cancellationToken);

        var email = $"{Guid.NewGuid():N}@guest.invalid";
        var guest = new UserAccount
        {
            DisplayName = "Conta de demonstração",
            Email = email,
            NormalizedEmail = AccountService.NormalizeEmail(email),
            CreatedAt = now,
            DemoExpiresAt = now.AddMinutes(jwt.LifetimeMinutes)
        };

        database.Users.Add(guest);
        DemoData.AddTo(database, guest);
        await database.SaveChangesAsync(cancellationToken);
        return jwt.Issue(guest, now);
    }

    public async Task EndAsync(Guid userId, CancellationToken cancellationToken)
    {
        var deleted = await database.Users
            .Where(user => user.Id == userId && user.DemoExpiresAt != null)
            .ExecuteDeleteAsync(cancellationToken);
        if (deleted == 0)
        {
            throw ApiException.NotFound("demo session");
        }
    }
}
