using Microsoft.EntityFrameworkCore;

namespace FinanceTracker.Api.Persistence.Migrations;

internal static class InitialSchemaModel
{
    private const string User = "FinanceTracker.Api.Domain.UserAccount";
    private const string Category = "FinanceTracker.Api.Domain.Category";
    private const string Transaction = "FinanceTracker.Api.Domain.FinancialTransaction";
    private const string Budget = "FinanceTracker.Api.Domain.MonthlyBudget";

    public static void Build(ModelBuilder model)
    {
        model.HasAnnotation("ProductVersion", "10.0.15")
            .HasAnnotation("Relational:MaxIdentifierLength", 63);
        model.UseIdentityByDefaultColumns();

        model.Entity(User, entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<string>("DisplayName").IsRequired().HasMaxLength(80).HasColumnType("character varying(80)");
            entity.Property<string>("Email").IsRequired().HasMaxLength(254).HasColumnType("character varying(254)");
            entity.Property<string>("NormalizedEmail").IsRequired().HasMaxLength(254).HasColumnType("character varying(254)");
            entity.Property<string>("PasswordHash").IsRequired().HasMaxLength(512).HasColumnType("character varying(512)");
            entity.Property<Guid>("SecurityStamp").HasColumnType("uuid");
            entity.Property<DateTimeOffset>("CreatedAt").HasColumnType("timestamp with time zone");
            entity.Property<uint>("Version").IsConcurrencyToken().ValueGeneratedOnAddOrUpdate()
                .HasColumnType("xid").HasColumnName("xmin");
            entity.HasKey("Id");
            entity.HasIndex("NormalizedEmail").IsUnique().HasDatabaseName("ux_users_email");
            entity.ToTable("users");
        });

        model.Entity(Category, entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<Guid>("UserId").HasColumnType("uuid");
            entity.Property<string>("Kind").IsRequired().HasMaxLength(7).HasColumnType("character varying(7)");
            entity.Property<string>("Name").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)");
            entity.Property<string>("NormalizedName").IsRequired().HasMaxLength(64).HasColumnType("character varying(64)");
            entity.HasKey("Id");
            entity.HasAlternateKey("UserId", "Id", "Kind");
            entity.HasIndex("UserId", "Kind", "NormalizedName").IsUnique().HasDatabaseName("ux_categories_name");
            entity.ToTable("categories", table =>
                table.HasCheckConstraint("ck_categories_kind", "\"Kind\" IN ('Income', 'Expense')"));
        });

        model.Entity(Transaction, entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<Guid>("UserId").HasColumnType("uuid");
            entity.Property<Guid>("CategoryId").HasColumnType("uuid");
            entity.Property<string>("Kind").IsRequired().HasMaxLength(7).HasColumnType("character varying(7)");
            entity.Property<decimal>("Amount").HasPrecision(11, 2).HasColumnType("numeric(11,2)");
            entity.Property<DateOnly>("Date").HasColumnType("date");
            entity.Property<string>("Description").HasMaxLength(200).HasColumnType("character varying(200)");
            entity.HasKey("Id");
            entity.HasIndex("UserId", "CategoryId", "Kind");
            entity.HasIndex("UserId", "Date", "Id").IsDescending(false, true, true);
            entity.HasIndex("UserId", "Kind", "CategoryId", "Date");
            entity.ToTable("transactions", table =>
            {
                table.HasCheckConstraint("ck_transactions_amount", "\"Amount\" > 0");
                table.HasCheckConstraint("ck_transactions_date", "\"Date\" BETWEEN DATE '1900-01-01' AND DATE '2100-12-31'");
            });
        });

        model.Entity(Budget, entity =>
        {
            entity.Property<Guid>("Id").ValueGeneratedOnAdd().HasColumnType("uuid");
            entity.Property<Guid>("UserId").HasColumnType("uuid");
            entity.Property<Guid>("CategoryId").HasColumnType("uuid");
            entity.Property<string>("Kind").IsRequired().HasMaxLength(7).HasColumnType("character varying(7)");
            entity.Property<DateOnly>("Month").HasColumnType("date");
            entity.Property<decimal>("Limit").HasPrecision(11, 2).HasColumnType("numeric(11,2)");
            entity.HasKey("Id");
            entity.HasIndex("UserId", "CategoryId", "Kind");
            entity.HasIndex("UserId", "Month", "CategoryId").IsUnique().HasDatabaseName("ux_budgets_month_category");
            entity.ToTable("budgets", table =>
            {
                table.HasCheckConstraint("ck_budgets_limit", "\"Limit\" > 0");
                table.HasCheckConstraint("ck_budgets_kind", "\"Kind\" = 'Expense'");
                table.HasCheckConstraint("ck_budgets_month",
                    "EXTRACT(DAY FROM \"Month\") = 1 AND \"Month\" BETWEEN DATE '1900-01-01' AND DATE '2100-12-01'");
            });
        });

        model.Entity(Category, entity => entity.HasOne(User, null).WithMany().HasForeignKey("UserId")
            .OnDelete(DeleteBehavior.Cascade).IsRequired());
        model.Entity(Transaction, entity =>
        {
            entity.HasOne(User, null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.HasOne(Category, "Category").WithMany()
                .HasForeignKey("UserId", "CategoryId", "Kind").HasPrincipalKey("UserId", "Id", "Kind")
                .OnDelete(DeleteBehavior.NoAction).IsRequired().HasConstraintName("fk_transactions_category");
        });
        model.Entity(Budget, entity =>
        {
            entity.HasOne(User, null).WithMany().HasForeignKey("UserId").OnDelete(DeleteBehavior.Cascade).IsRequired();
            entity.HasOne(Category, "Category").WithMany()
                .HasForeignKey("UserId", "CategoryId", "Kind").HasPrincipalKey("UserId", "Id", "Kind")
                .OnDelete(DeleteBehavior.NoAction).IsRequired().HasConstraintName("fk_budgets_category");
        });
    }
}
