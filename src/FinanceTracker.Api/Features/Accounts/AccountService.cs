using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Persistence;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Features.Accounts;

public sealed class AccountService(
    FinanceDbContext database,
    IPasswordHasher<UserAccount> passwordHasher,
    UnknownAccount unknownAccount,
    JwtSettings jwt,
    TimeProvider clock)
{
    public async Task<UserResponse> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken)
    {
        var email = request.Email.Trim();
        var user = new UserAccount
        {
            Email = email,
            NormalizedEmail = NormalizeEmail(email),
            DisplayName = request.DisplayName.Trim(),
            CreatedAt = clock.GetUtcNow()
        };
        user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
        database.Users.Add(user);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    public async Task<LoginResponse> LoginAsync(LoginRequest request, CancellationToken cancellationToken)
    {
        var email = NormalizeEmail(request.Email);
        var user = await database.Users.SingleOrDefaultAsync(
            account => account.NormalizedEmail == email && account.DemoExpiresAt == null, cancellationToken);
        var passwordUser = user ?? unknownAccount.User;
        var verification = passwordHasher.VerifyHashedPassword(passwordUser, passwordUser.PasswordHash, request.Password);
        if (user is null || verification == PasswordVerificationResult.Failed)
        {
            throw ApiException.InvalidCredentials();
        }

        if (verification == PasswordVerificationResult.SuccessRehashNeeded)
        {
            user.PasswordHash = passwordHasher.HashPassword(user, request.Password);
            await database.SaveChangesAsync(cancellationToken);
        }

        return jwt.Issue(user, clock.GetUtcNow());
    }

    public async Task<UserResponse> GetAsync(Guid id, CancellationToken cancellationToken) =>
        ToResponse(await FindAsync(id, cancellationToken));

    public async Task<UserResponse> UpdateAsync(Guid id, UpdateProfileRequest request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);
        VerifyCurrentPassword(user, request.CurrentPassword);
        user.DisplayName = request.DisplayName.Trim();
        user.Email = request.Email.Trim();
        user.NormalizedEmail = NormalizeEmail(user.Email);
        await database.SaveChangesAsync(cancellationToken);
        return ToResponse(user);
    }

    public async Task ChangePasswordAsync(Guid id, ChangePasswordRequest request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);
        VerifyCurrentPassword(user, request.CurrentPassword);
        user.PasswordHash = passwordHasher.HashPassword(user, request.NewPassword);
        user.SecurityStamp = Guid.NewGuid();
        await database.SaveChangesAsync(cancellationToken);
    }

    public async Task DeleteAsync(Guid id, DeleteAccountRequest request, CancellationToken cancellationToken)
    {
        var user = await FindAsync(id, cancellationToken);
        VerifyCurrentPassword(user, request.CurrentPassword);
        database.Users.Remove(user);
        await database.SaveChangesAsync(cancellationToken);
    }

    public static string NormalizeEmail(string email) => email.Trim().ToUpperInvariant();

    public static UserResponse ToResponse(UserAccount user) =>
        new(user.Id, user.DisplayName, user.Email, user.CreatedAt, user.DemoExpiresAt.HasValue);

    private async Task<UserAccount> FindAsync(Guid id, CancellationToken cancellationToken) =>
        await database.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken)
        ?? throw ApiException.NotFound("account");

    private void VerifyCurrentPassword(UserAccount user, string password)
    {
        if (user.DemoExpiresAt.HasValue)
        {
            throw ApiException.DemoAccountRestricted();
        }

        if (passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password) == PasswordVerificationResult.Failed)
        {
            throw ApiException.Invalid("currentPassword", "The current password is incorrect.");
        }
    }
}
