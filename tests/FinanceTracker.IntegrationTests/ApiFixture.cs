using System.Security.Cryptography;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;
using Npgsql;

namespace FinanceTracker.IntegrationTests;

public sealed class ApiFixture : IAsyncLifetime
{
    private readonly string databaseName = $"finance_tracker_test_{Guid.NewGuid():N}";
    private readonly string signingKey = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));
    private string adminConnection = string.Empty;
    private bool databaseCreated;

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;
    public string ConnectionString { get; private set; } = string.Empty;

    public async Task InitializeAsync()
    {
        adminConnection = Environment.GetEnvironmentVariable("FINANCE_TRACKER_TEST_POSTGRES")
            ?? throw new InvalidOperationException(
                "Set FINANCE_TRACKER_TEST_POSTGRES to a disposable PostgreSQL server with CREATE DATABASE access.");
        ConnectionString = new NpgsqlConnectionStringBuilder(adminConnection) { Database = databaseName }.ConnectionString;
        await using var connection = new NpgsqlConnection(adminConnection);
        await connection.OpenAsync();
        await using var create = new NpgsqlCommand($"CREATE DATABASE \"{databaseName}\"", connection);
        await create.ExecuteNonQueryAsync();
        databaseCreated = true;
        Factory = BuildFactory();
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        if (databaseCreated)
        {
            await using var pool = new NpgsqlConnection(ConnectionString);
            NpgsqlConnection.ClearPool(pool);
            await using var connection = new NpgsqlConnection(adminConnection);
            await connection.OpenAsync();
            await using var drop = new NpgsqlCommand($"DROP DATABASE \"{databaseName}\" WITH (FORCE)", connection);
            await drop.ExecuteNonQueryAsync();
        }
    }

    public WebApplicationFactory<Program> BuildFactory(
        string environment = "Testing", bool demo = false, int credentialPermitLimit = 200) =>
        new TestApplication(new Dictionary<string, string?>
        {
            ["ConnectionStrings:FinanceDb"] = ConnectionString,
            ["Database:MigrateOnStartup"] = "true",
            ["Jwt:SigningKey"] = signingKey,
            ["Auth:CredentialPermitLimit"] = credentialPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture),
            ["Demo:Enabled"] = demo.ToString(),
            ["Demo:Password"] = DemoPassword
        }, environment);

    public static HttpClient CreateClient(WebApplicationFactory<Program> factory) =>
        factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false
        });

    public const string DemoPassword = "integration-demo-password";

    private sealed class TestApplication(Dictionary<string, string?> settings, string environment)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.ConfigureAppConfiguration((_, configuration) => configuration.AddInMemoryCollection(settings));
        }
    }
}
