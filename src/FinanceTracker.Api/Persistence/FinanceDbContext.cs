using FinanceTracker.Api.Domain;
using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Persistence;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<UserAccount> Users => Set<UserAccount>();
    public DbSet<Category> Categories => Set<Category>();
    public DbSet<FinancialTransaction> Transactions => Set<FinancialTransaction>();
    public DbSet<MonthlyBudget> Budgets => Set<MonthlyBudget>();

    protected override void OnModelCreating(ModelBuilder model)
    {
        var users = model.Entity<UserAccount>();
        users.ToTable("users");
        users.Property(user => user.Email).HasMaxLength(254);
        users.Property(user => user.NormalizedEmail).HasMaxLength(254);
        users.Property(user => user.DisplayName).HasMaxLength(80);
        users.Property(user => user.PasswordHash).HasMaxLength(512);
        users.Property(user => user.Version).IsRowVersion();
        users.HasIndex(user => user.NormalizedEmail).IsUnique().HasDatabaseName("ux_users_email");
        users.HasIndex(user => user.DemoExpiresAt).HasFilter("\"DemoExpiresAt\" IS NOT NULL");

        var categories = model.Entity<Category>();
        categories.ToTable("categories", table =>
            table.HasCheckConstraint("ck_categories_kind", "\"Kind\" IN ('Income', 'Expense')"));
        categories.Property(category => category.Name).HasMaxLength(64);
        categories.Property(category => category.NormalizedName).HasMaxLength(64);
        categories.Property(category => category.Kind).HasConversion<string>().HasMaxLength(7);
        categories.HasAlternateKey(category => new { category.UserId, category.Id, category.Kind });
        categories.HasIndex(category => new { category.UserId, category.Kind, category.NormalizedName })
            .IsUnique().HasDatabaseName("ux_categories_name");
        categories.HasOne<UserAccount>().WithMany().HasForeignKey(category => category.UserId);

        var transactions = model.Entity<FinancialTransaction>();
        transactions.ToTable("transactions", table =>
        {
            table.HasCheckConstraint("ck_transactions_amount", "\"Amount\" > 0");
            table.HasCheckConstraint("ck_transactions_date", "\"Date\" BETWEEN DATE '1900-01-01' AND DATE '2100-12-31'");
        });
        transactions.Property(transaction => transaction.Kind).HasConversion<string>().HasMaxLength(7);
        transactions.Property(transaction => transaction.Amount).HasPrecision(11, 2);
        transactions.Property(transaction => transaction.Description).HasMaxLength(200);
        transactions.HasIndex(transaction => new { transaction.UserId, transaction.Date, transaction.Id })
            .IsDescending(false, true, true);
        transactions.HasIndex(transaction => new { transaction.UserId, transaction.Kind, transaction.CategoryId, transaction.Date });
        transactions.HasOne<UserAccount>().WithMany().HasForeignKey(transaction => transaction.UserId);
        transactions.HasOne(transaction => transaction.Category).WithMany()
            .HasForeignKey(transaction => new { transaction.UserId, transaction.CategoryId, transaction.Kind })
            .HasPrincipalKey(category => new { category.UserId, category.Id, category.Kind })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_transactions_category");

        var budgets = model.Entity<MonthlyBudget>();
        budgets.ToTable("budgets", table =>
        {
            table.HasCheckConstraint("ck_budgets_limit", "\"Limit\" > 0");
            table.HasCheckConstraint("ck_budgets_kind", "\"Kind\" = 'Expense'");
            table.HasCheckConstraint("ck_budgets_month",
                "EXTRACT(DAY FROM \"Month\") = 1 AND \"Month\" BETWEEN DATE '1900-01-01' AND DATE '2100-12-01'");
        });
        budgets.Property(budget => budget.Kind).HasConversion<string>().HasMaxLength(7);
        budgets.Property(budget => budget.Limit).HasPrecision(11, 2);
        budgets.HasIndex(budget => new { budget.UserId, budget.Month, budget.CategoryId })
            .IsUnique().HasDatabaseName("ux_budgets_month_category");
        budgets.HasOne<UserAccount>().WithMany().HasForeignKey(budget => budget.UserId);
        budgets.HasOne(budget => budget.Category).WithMany()
            .HasForeignKey(budget => new { budget.UserId, budget.CategoryId, budget.Kind })
            .HasPrincipalKey(category => new { category.UserId, category.Id, category.Kind })
            .OnDelete(DeleteBehavior.NoAction).HasConstraintName("fk_budgets_category");
    }
}
