using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FinanceTracker.Api.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261207000000_InitialSchema")]
public sealed class InitialSchema : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE users (
                "Id" uuid NOT NULL,
                "DisplayName" character varying(80) NOT NULL,
                "Email" character varying(254) NOT NULL,
                "NormalizedEmail" character varying(254) NOT NULL,
                "PasswordHash" character varying(512) NOT NULL,
                "SecurityStamp" uuid NOT NULL,
                "CreatedAt" timestamp with time zone NOT NULL,
                CONSTRAINT "PK_users" PRIMARY KEY ("Id")
            );
            CREATE UNIQUE INDEX ux_users_email ON users ("NormalizedEmail");

            CREATE TABLE categories (
                "Id" uuid NOT NULL,
                "UserId" uuid NOT NULL,
                "Kind" character varying(7) NOT NULL,
                "Name" character varying(64) NOT NULL,
                "NormalizedName" character varying(64) NOT NULL,
                CONSTRAINT "PK_categories" PRIMARY KEY ("Id"),
                CONSTRAINT "AK_categories_UserId_Id_Kind" UNIQUE ("UserId", "Id", "Kind"),
                CONSTRAINT "FK_categories_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE,
                CONSTRAINT ck_categories_kind CHECK ("Kind" IN ('Income', 'Expense'))
            );
            CREATE UNIQUE INDEX ux_categories_name ON categories ("UserId", "Kind", "NormalizedName");

            CREATE TABLE transactions (
                "Id" uuid NOT NULL,
                "UserId" uuid NOT NULL,
                "CategoryId" uuid NOT NULL,
                "Kind" character varying(7) NOT NULL,
                "Amount" numeric(11,2) NOT NULL,
                "Date" date NOT NULL,
                "Description" character varying(200),
                CONSTRAINT "PK_transactions" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_transactions_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE,
                CONSTRAINT fk_transactions_category FOREIGN KEY ("UserId", "CategoryId", "Kind")
                    REFERENCES categories ("UserId", "Id", "Kind"),
                CONSTRAINT ck_transactions_amount CHECK ("Amount" > 0),
                CONSTRAINT ck_transactions_date CHECK ("Date" BETWEEN DATE '1900-01-01' AND DATE '2100-12-31')
            );
            CREATE INDEX "IX_transactions_UserId_Date_Id" ON transactions ("UserId", "Date" DESC, "Id" DESC);
            CREATE INDEX "IX_transactions_UserId_CategoryId_Kind" ON transactions ("UserId", "CategoryId", "Kind");
            CREATE INDEX "IX_transactions_UserId_Kind_CategoryId_Date"
                ON transactions ("UserId", "Kind", "CategoryId", "Date");

            CREATE TABLE budgets (
                "Id" uuid NOT NULL,
                "UserId" uuid NOT NULL,
                "CategoryId" uuid NOT NULL,
                "Kind" character varying(7) NOT NULL,
                "Month" date NOT NULL,
                "Limit" numeric(11,2) NOT NULL,
                CONSTRAINT "PK_budgets" PRIMARY KEY ("Id"),
                CONSTRAINT "FK_budgets_users_UserId" FOREIGN KEY ("UserId") REFERENCES users ("Id") ON DELETE CASCADE,
                CONSTRAINT fk_budgets_category FOREIGN KEY ("UserId", "CategoryId", "Kind")
                    REFERENCES categories ("UserId", "Id", "Kind"),
                CONSTRAINT ck_budgets_limit CHECK ("Limit" > 0),
                CONSTRAINT ck_budgets_kind CHECK ("Kind" = 'Expense'),
                CONSTRAINT ck_budgets_month CHECK (
                    EXTRACT(DAY FROM "Month") = 1 AND "Month" BETWEEN DATE '1900-01-01' AND DATE '2100-12-01'
                )
            );
            CREATE UNIQUE INDEX ux_budgets_month_category ON budgets ("UserId", "Month", "CategoryId");
            CREATE INDEX "IX_budgets_UserId_CategoryId_Kind" ON budgets ("UserId", "CategoryId", "Kind");
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable("budgets");
        migrationBuilder.DropTable("transactions");
        migrationBuilder.DropTable("categories");
        migrationBuilder.DropTable("users");
    }

    protected override void BuildTargetModel(ModelBuilder modelBuilder) => InitialSchemaModel.Build(modelBuilder);
}
