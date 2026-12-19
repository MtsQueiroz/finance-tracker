using System.Net;
using System.Net.Http.Json;
using System.Security.Cryptography;
using System.Text.Json;
using FinanceTracker.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace FinanceTracker.IntegrationTests;

public sealed class ApiContractTests
{
    [Theory]
    [InlineData("application/json")]
    [InlineData("text/html")]
    public async Task UnauthorizedResponsesHaveProblemDetailsAndAreNotCacheable(string accept)
    {
        await using var app = new ContractApplication();
        using var client = ApiFixture.CreateClient(app);
        client.DefaultRequestHeaders.Add("Accept", accept);
        using var response = await client.GetAsync("/api/users/me");

        await AssertProblemAsync(response, HttpStatusCode.Unauthorized);
        Assert.Equal("Bearer", Assert.Single(response.Headers.WwwAuthenticate).Scheme);
    }

    [Theory]
    [InlineData("displayName", "A\0B")]
    [InlineData("email", "a\0b@example.test")]
    public async Task RegistrationRejectsNullCharactersBeforeAccessingTheDatabase(string field, string value)
    {
        await using var app = new ContractApplication();
        using var client = ApiFixture.CreateClient(app);
        var input = new Dictionary<string, string>
        {
            ["displayName"] = "Example User",
            ["email"] = "example@example.test",
            ["password"] = "example-password"
        };
        input[field] = value;
        using var response = await client.PostAsJsonAsync("/api/auth/register", input);

        var problem = await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        Assert.Contains(problem.GetProperty("errors").EnumerateObject(),
            error => error.Name.Equals(field, StringComparison.OrdinalIgnoreCase));
    }

    [Fact]
    public async Task CredentialRequestsAreRateLimitedWithProblemDetails()
    {
        await using var app = new ContractApplication(credentialPermitLimit: 2);
        using var client = ApiFixture.CreateClient(app);
        var invalid = new { email = "", password = "" };
        for (var attempt = 0; attempt < 2; attempt++)
        {
            using var response = await client.PostAsJsonAsync("/api/auth/login", invalid);
            await AssertProblemAsync(response, HttpStatusCode.BadRequest);
        }

        using var rejected = await client.PostAsJsonAsync("/api/auth/login", invalid);
        await AssertProblemAsync(rejected, HttpStatusCode.TooManyRequests);
        Assert.NotNull(rejected.Headers.RetryAfter);
        using var demo = await client.PostAsync("/api/demo", null);
        await AssertProblemAsync(demo, HttpStatusCode.TooManyRequests);
    }

    [Theory]
    [InlineData("Staging")]
    [InlineData("Production")]
    public async Task CredentialRoutesRedirectHttpToHttpsOutsideDevelopment(string environment)
    {
        await using var app = new ContractApplication(environment);
        using var client = app.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("http://financetracker.example"),
            AllowAutoRedirect = false
        });
        using var redirected = await client.PostAsJsonAsync("/api/auth/login", new { });

        Assert.Equal(HttpStatusCode.TemporaryRedirect, redirected.StatusCode);
        Assert.Equal("https://financetracker.example/api/auth/login", redirected.Headers.Location?.AbsoluteUri);
        Assert.True(redirected.Headers.CacheControl?.NoStore);
    }

    [Fact]
    public async Task TheCommittedSchemaMatchesTheCurrentPostgresModel()
    {
        await using var app = new ContractApplication();
        await using var scope = app.Services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<FinanceDbContext>();

        Assert.NotEmpty(database.Database.GetMigrations());
        Assert.False(database.Database.HasPendingModelChanges());
    }

    private static async Task<JsonElement> AssertProblemAsync(HttpResponseMessage response, HttpStatusCode status)
    {
        Assert.Equal(status, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.True(response.Headers.CacheControl?.NoStore);
        Assert.Equal("nosniff", Assert.Single(response.Headers.GetValues("X-Content-Type-Options")));
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal((int)status, problem.GetProperty("status").GetInt32());
        Assert.False(string.IsNullOrWhiteSpace(problem.GetProperty("traceId").GetString()));
        return problem;
    }

    private sealed class ContractApplication(string environment = "Testing", int credentialPermitLimit = 15)
        : WebApplicationFactory<Program>
    {
        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment(environment);
            builder.UseSetting("https_port", "443");
            builder.ConfigureAppConfiguration((_, configuration) =>
                configuration.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["ConnectionStrings:FinanceDb"] = "Host=127.0.0.1;Port=1;Database=unused;Timeout=1",
                    ["Database:MigrateOnStartup"] = "false",
                    ["Demo:Enabled"] = "false",
                    ["Jwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["Auth:CredentialPermitLimit"] = credentialPermitLimit.ToString(System.Globalization.CultureInfo.InvariantCulture)
                }));
        }
    }
}
