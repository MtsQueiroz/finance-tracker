using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;

namespace FinanceTracker.Api.Persistence.Migrations;

[DbContext(typeof(FinanceDbContext))]
public sealed class FinanceDbContextModelSnapshot : ModelSnapshot
{
    protected override void BuildModel(ModelBuilder modelBuilder) => DemoSessions.BuildSchema(modelBuilder);
}
