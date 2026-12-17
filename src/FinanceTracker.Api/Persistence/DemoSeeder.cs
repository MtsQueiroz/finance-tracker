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
        var today = DateOnly.FromDateTime(now.UtcDateTime);
        var month = new DateOnly(today.Year, today.Month, 1);
        var previousMonth = month.AddMonths(-1);
        var user = new UserAccount
        {
            DisplayName = "Conta de demonstração",
            Email = Email,
            NormalizedEmail = normalizedEmail,
            CreatedAt = now
        };
        user.PasswordHash = passwordHasher.HashPassword(user, password);
        database.Users.Add(user);

        var salary = NewCategory(user.Id, "Salário", TransactionKind.Income);
        var freelance = NewCategory(user.Id, "Freelance", TransactionKind.Income);
        var housing = NewCategory(user.Id, "Moradia", TransactionKind.Expense);
        var groceries = NewCategory(user.Id, "Alimentação", TransactionKind.Expense);
        var transport = NewCategory(user.Id, "Transporte", TransactionKind.Expense);
        var leisure = NewCategory(user.Id, "Lazer", TransactionKind.Expense);
        database.Categories.AddRange(salary, freelance, housing, groceries, transport, leisure);
        database.Transactions.AddRange(
            Entry(salary, month, 4450m, "Salário mensal"),
            Entry(freelance, today, 450m, "Projeto freelance"),
            Entry(housing, month, 1450m, "Aluguel"),
            Entry(groceries, month, 235.80m, "Supermercado"),
            Entry(groceries, today, 119.35m, "Feira"),
            Entry(transport, today, 180m, "Recarga de transporte"),
            Entry(leisure, today, 170m, "Cinema e jantar"),
            Entry(salary, previousMonth, 4450m, "Salário mensal"),
            Entry(housing, previousMonth, 1450m, "Aluguel"),
            Entry(groceries, previousMonth.AddDays(12), 380.90m, "Supermercado"));
        database.Budgets.AddRange(
            NewBudget(groceries, month, 650m),
            NewBudget(transport, month, 260m),
            NewBudget(leisure, month, 150m),
            NewBudget(groceries, previousMonth, 650m));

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

    private static Category NewCategory(Guid userId, string name, TransactionKind kind) =>
        new() { UserId = userId, Name = name, NormalizedName = name.ToUpperInvariant(), Kind = kind };

    private static FinancialTransaction Entry(Category category, DateOnly date, decimal amount, string description) =>
        new()
        {
            UserId = category.UserId, CategoryId = category.Id, Kind = category.Kind,
            Date = date, Amount = amount, Description = description
        };

    private static MonthlyBudget NewBudget(Category category, DateOnly month, decimal limit) =>
        new() { UserId = category.UserId, CategoryId = category.Id, Month = month, Limit = limit };
}
