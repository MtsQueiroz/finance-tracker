using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace FinanceTracker.Api.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
[Migration("20261219000000_DemoSessions")]
public sealed class DemoSessions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTimeOffset>(
            name: "DemoExpiresAt", table: "users", type: "timestamp with time zone", nullable: true);
        migrationBuilder.CreateIndex(
            name: "IX_users_DemoExpiresAt", table: "users", column: "DemoExpiresAt",
            filter: "\"DemoExpiresAt\" IS NOT NULL");
    }

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "DemoExpiresAt", table: "users");

    protected override void BuildTargetModel(ModelBuilder modelBuilder) => BuildSchema(modelBuilder);

    internal static void BuildSchema(ModelBuilder model)
    {
        InitialSchemaModel.Build(model);
        model.Entity("FinanceTracker.Api.Domain.UserAccount", entity =>
        {
            entity.Property<DateTimeOffset?>("DemoExpiresAt").HasColumnType("timestamp with time zone");
            entity.HasIndex("DemoExpiresAt").HasFilter("\"DemoExpiresAt\" IS NOT NULL");
        });
    }
}
