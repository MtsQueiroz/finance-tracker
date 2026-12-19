using System.Text.Json.Serialization;
using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Accounts;
using FinanceTracker.Api.Features.Budgets;
using FinanceTracker.Api.Features.Categories;
using FinanceTracker.Api.Features.Reports;
using FinanceTracker.Api.Features.Transactions;
using FinanceTracker.Api.Persistence;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.OpenApi.Models;

var builder = WebApplication.CreateBuilder(args);
builder.WebHost.ConfigureKestrel(server => server.Limits.MaxRequestBodySize = 32 * 1024);
builder.Services.AddDbContext<FinanceDbContext>((services, options) =>
    options.UseNpgsql(services.GetRequiredService<IConfiguration>().GetConnectionString("FinanceDb")));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<IPasswordHasher<UserAccount>, PasswordHasher<UserAccount>>();
builder.Services.Configure<PasswordHasherOptions>(options => options.IterationCount = 250_000);
builder.Services.AddSingleton<UnknownAccount>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddScoped<CategoryService>();
builder.Services.AddScoped<TransactionService>();
builder.Services.AddScoped<BudgetService>();
builder.Services.AddScoped<ReportService>();
builder.Services.AddScoped<DemoSeeder>();
builder.Services.AddScoped<DemoSessionService>();
builder.Services.AddFinanceAuthentication();
builder.Services.AddAuthorization();
builder.Services.AddCredentialRateLimiting(builder.Configuration);
builder.Services.AddApiProblemResponses();
builder.Services.AddControllers()
    .AddJsonOptions(options => options.JsonSerializerOptions.Converters.Add(
        new JsonStringEnumConverter<TransactionKind>(allowIntegerValues: false)));
builder.Services.AddHealthChecks().AddCheck<DatabaseHealthCheck>("postgres");
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    options.SwaggerDoc("v1", new OpenApiInfo
    {
        Title = "Finance Tracker API",
        Version = "v1",
        Description = "Personal transactions, categories, monthly budgets and period reports."
    });
    options.AddSecurityDefinition("Bearer", new OpenApiSecurityScheme
    {
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        Description = "Copy the accessToken returned by POST /api/auth/login."
    });
    options.OperationFilter<BearerSecurityFilter>();
});

var app = builder.Build();
_ = app.Services.GetRequiredService<JwtSettings>();
if (string.IsNullOrWhiteSpace(app.Configuration.GetConnectionString("FinanceDb")))
{
    throw new InvalidOperationException("Configure ConnectionStrings:FinanceDb before starting the API.");
}

var swaggerEnabled = app.Environment.IsDevelopment();
var demoEnabled = app.Configuration.GetValue<bool>("Demo:Enabled");
if (demoEnabled && !swaggerEnabled)
{
    throw new InvalidOperationException("Demonstration data is only available in the Development environment.");
}

var migrateOnStartup = app.Configuration.GetValue<bool>("Database:MigrateOnStartup");
if (migrateOnStartup || demoEnabled)
{
    await using var scope = app.Services.CreateAsyncScope();
    if (migrateOnStartup)
    {
        await scope.ServiceProvider.GetRequiredService<FinanceDbContext>().Database.MigrateAsync();
    }

    if (demoEnabled)
    {
        await scope.ServiceProvider.GetRequiredService<DemoSeeder>().SeedAsync(app.Lifetime.ApplicationStopping);
    }
}

app.UseExceptionHandler();
app.UseResponseSecurityHeaders(swaggerEnabled);
app.UseApiStatusPages();
if (!app.Environment.IsDevelopment())
{
    app.UseHsts();
    app.UseHttpsRedirection();
    app.Use(async (context, next) =>
    {
        if (!context.Request.IsHttps && context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = StatusCodes.Status400BadRequest;
            return;
        }

        await next(context);
    });
}

if (swaggerEnabled)
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseDefaultFiles();
app.UseStaticFiles();
app.UseRouting();
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();
app.MapHealthChecks("/health/live", new HealthCheckOptions { Predicate = _ => false }).AllowAnonymous();
app.MapHealthChecks("/health/ready").AllowAnonymous();
app.MapGet("/api/demo", () => Results.Ok(new
    { enabled = demoEnabled, email = demoEnabled ? DemoSeeder.Email : null, swaggerEnabled }))
    .AllowAnonymous();
app.Run();

public partial class Program { }
