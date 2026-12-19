using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using FinanceTracker.Api.Api;
using FinanceTracker.Api.Domain;
using FinanceTracker.Api.Features.Accounts;
using FinanceTracker.Api.Features.Budgets;
using FinanceTracker.Api.Features.Categories;
using FinanceTracker.Api.Features.Reports;
using FinanceTracker.Api.Features.Transactions;
using Npgsql;

namespace FinanceTracker.IntegrationTests;

public sealed class ApiTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Password = "integration-test-password";
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter<TransactionKind>() }
    };

    [Fact]
    public async Task AccountsValidateCredentialsProtectSecretsAndRevokeTokensAfterPasswordChanges()
    {
        using var anonymous = ApiFixture.CreateClient(fixture.Factory);
        var email = NewEmail();
        await AssertStatusAsync(HttpStatusCode.BadRequest, anonymous.PostAsJsonAsync("/api/auth/register",
            new { email = "invalid", displayName = " ", password = "short" }));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, anonymous.GetAsync("/api/users/me"));
        var account = await RegisterAsync(anonymous, email);
        await AssertStatusAsync(HttpStatusCode.Conflict, anonymous.PostAsJsonAsync("/api/auth/register",
            new { email = email.ToUpperInvariant(), displayName = "Duplicate", password = Password }));
        var wrong = await ReadAsync<JsonElement>(await anonymous.PostAsJsonAsync("/api/auth/login",
            new { email, password = "incorrect-password" }), HttpStatusCode.Unauthorized);
        var missing = await ReadAsync<JsonElement>(await anonymous.PostAsJsonAsync("/api/auth/login",
            new { email = NewEmail(), password = "incorrect-password" }), HttpStatusCode.Unauthorized);
        Assert.Equal(wrong.GetProperty("detail").GetString(), missing.GetProperty("detail").GetString());
        Assert.NotEqual(Password, await ReadStoredHashAsync(account.Id));

        var session = await SignInAsync(anonymous, email.ToUpperInvariant());
        using var signedIn = ApiFixture.CreateClient(fixture.Factory);
        var parts = session.AccessToken.Split('.');
        parts[2] = (parts[2][0] == 'A' ? "B" : "A") + parts[2][1..];
        SetToken(signedIn, string.Join('.', parts));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, signedIn.GetAsync("/api/users/me"));
        SetToken(signedIn, session.AccessToken);

        var updatedEmail = NewEmail();
        var profile = await ReadAsync<UserResponse>(await signedIn.PutAsJsonAsync("/api/users/me",
            new { displayName = "Updated name", email = updatedEmail, currentPassword = Password }), HttpStatusCode.OK);
        Assert.Equal(updatedEmail, profile.Email);
        var badPassword = await ReadAsync<JsonElement>(await signedIn.PutAsJsonAsync("/api/users/me/password",
            new { currentPassword = "incorrect-password", newPassword = "replacement-password" }), HttpStatusCode.BadRequest);
        Assert.True(badPassword.GetProperty("errors").TryGetProperty("currentPassword", out _));
        await AssertStatusAsync(HttpStatusCode.NoContent, signedIn.PutAsJsonAsync("/api/users/me/password",
            new { currentPassword = Password, newPassword = "replacement-password" }));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, signedIn.GetAsync("/api/users/me"));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, anonymous.PostAsJsonAsync("/api/auth/login",
            new { email = updatedEmail, password = Password }));
        Assert.Equal(account.Id, (await SignInAsync(anonymous, updatedEmail, "replacement-password")).User.Id);
    }

    [Fact]
    public async Task OtherAccountsCannotReadModifyDeleteOrReferencePrivateRecords()
    {
        using var owner = await NewSignedInClientAsync();
        using var other = await NewSignedInClientAsync();
        var category = await CreateCategoryAsync(owner, "Private", TransactionKind.Expense);
        var transaction = await CreateTransactionAsync(owner, category, "2026-12-07", 10m);
        var budget = await CreateBudgetAsync(owner, category, "2026-12-01", 50m);
        var transactionBody = new { categoryId = category.Id, kind = "Expense", date = "2026-12-07", amount = 10m };
        var budgetBody = new { categoryId = category.Id, month = "2026-12-01", limit = 50m };

        foreach (var path in new[]
        {
            $"/api/categories/{category.Id}", $"/api/transactions/{transaction.Id}", $"/api/budgets/{budget.Id}"
        })
        {
            await AssertStatusAsync(HttpStatusCode.NotFound, other.GetAsync(path));
            await AssertStatusAsync(HttpStatusCode.NotFound, other.DeleteAsync(path));
        }

        await AssertStatusAsync(HttpStatusCode.NotFound, other.PutAsJsonAsync($"/api/categories/{category.Id}", new { name = "Renamed" }));
        await AssertStatusAsync(HttpStatusCode.NotFound, other.PutAsJsonAsync($"/api/transactions/{transaction.Id}", transactionBody));
        await AssertStatusAsync(HttpStatusCode.NotFound, other.PutAsJsonAsync($"/api/budgets/{budget.Id}", budgetBody));
        await AssertStatusAsync(HttpStatusCode.NotFound, other.PostAsJsonAsync("/api/transactions", transactionBody));
        await AssertStatusAsync(HttpStatusCode.NotFound, other.PostAsJsonAsync("/api/budgets", budgetBody));
        Assert.Empty((await ReadAsync<PageResult<CategoryResponse>>(await other.GetAsync("/api/categories"), HttpStatusCode.OK)).Items);
        Assert.Empty((await ReadAsync<PageResult<TransactionResponse>>(await other.GetAsync("/api/transactions"), HttpStatusCode.OK)).Items);
        Assert.Empty((await ReadAsync<PageResult<BudgetResponse>>(await other.GetAsync("/api/budgets?month=2026-12-01"), HttpStatusCode.OK)).Items);
        var report = await SummaryAsync(other, "2026-12-01", "2026-12-31");
        Assert.Equal(0m, report.Balance);
        Assert.Empty(report.Categories);
        Assert.All(report.CashFlow, point =>
        {
            Assert.Equal(0m, point.Income);
            Assert.Equal(0m, point.Expense);
        });

        var otherAccount = await ReadAsync<UserResponse>(await other.GetAsync("/api/users/me"), HttpStatusCode.OK);
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var invalid = new NpgsqlCommand("""
            INSERT INTO transactions ("Id", "UserId", "CategoryId", "Kind", "Amount", "Date")
            VALUES (@id, @owner, @category, 'Expense', 10, DATE '2026-12-07')
            """, connection);
        invalid.Parameters.AddWithValue("id", Guid.NewGuid());
        invalid.Parameters.AddWithValue("owner", otherAccount.Id);
        invalid.Parameters.AddWithValue("category", category.Id);
        var failure = await Assert.ThrowsAsync<PostgresException>(() => invalid.ExecuteNonQueryAsync());
        Assert.Equal("fk_transactions_category", failure.ConstraintName);
    }

    [Fact]
    public async Task TransactionFiltersPaginationAndReportsUseInclusiveDatesAndPreciseAmounts()
    {
        using var client = await NewSignedInClientAsync();
        var salary = await CreateCategoryAsync(client, "Salary", TransactionKind.Income);
        var food = await CreateCategoryAsync(client, "Food", TransactionKind.Expense);
        var income = await CreateTransactionAsync(client, salary, "2026-12-01", 120.10m);
        var expense = await CreateTransactionAsync(client, food, "2026-12-31", 20.17m);
        await CreateTransactionAsync(client, food, "2027-01-01", 50m);
        var page = await ReadAsync<PageResult<TransactionResponse>>(await client.GetAsync(
            "/api/transactions?from=2026-12-01&to=2026-12-31&pageSize=1"), HttpStatusCode.OK);
        Assert.Equal(2, page.TotalCount);
        Assert.Equal(2, page.TotalPages);
        Assert.Equal(expense.Id, Assert.Single(page.Items).Id);
        var second = await ReadAsync<PageResult<TransactionResponse>>(await client.GetAsync(
            "/api/transactions?from=2026-12-01&to=2026-12-31&pageSize=1&page=2"), HttpStatusCode.OK);
        Assert.Equal(income.Id, Assert.Single(second.Items).Id);
        var beyondLast = await ReadAsync<PageResult<TransactionResponse>>(await client.GetAsync(
            "/api/transactions?from=2026-12-01&to=2026-12-31&pageSize=1&page=1000000"), HttpStatusCode.OK);
        Assert.Equal(2, beyondLast.TotalCount);
        Assert.Empty(beyondLast.Items);
        var filtered = await ReadAsync<PageResult<TransactionResponse>>(await client.GetAsync(
            $"/api/transactions?to=2026-12-31&kind=Expense&categoryId={food.Id}"), HttpStatusCode.OK);
        Assert.Equal(expense.Id, Assert.Single(filtered.Items).Id);
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.GetAsync("/api/transactions?kind=999"));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.GetAsync("/api/transactions?pageSize=101"));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.GetAsync("/api/reports/summary?from=2026-12-31&to=2026-12-01"));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/transactions",
            new { categoryId = food.Id, kind = "Expense", date = "2026-12-01", amount = 1.001m }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/transactions",
            new { categoryId = food.Id, kind = "Expense", date = "2026-12-01", amount = 1m, description = "a\0b" }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/transactions",
            new { categoryId = food.Id, kind = "Income", date = "2026-12-01", amount = 10m }));

        var report = await SummaryAsync(client, "2026-12-01", "2026-12-31");
        Assert.Equal(120.10m, report.Income);
        Assert.Equal(20.17m, report.Expense);
        Assert.Equal(99.93m, report.Balance);
        Assert.Equal(2, report.Categories.Count);
        Assert.Collection(report.CashFlow,
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 1), new(2026, 12, 7), 120.10m, 0m), point),
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 8), new(2026, 12, 14), 0m, 0m), point),
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 15), new(2026, 12, 21), 0m, 0m), point),
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 22), new(2026, 12, 28), 0m, 0m), point),
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 29), new(2026, 12, 31), 0m, 20.17m), point));

        var byDay = await SummaryAsync(client, "2026-12-31", "2027-01-01");
        Assert.Collection(byDay.CashFlow,
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 31), new(2026, 12, 31), 0m, 20.17m), point),
            point => Assert.Equal(new CashFlowPoint(new(2027, 1, 1), new(2027, 1, 1), 0m, 50m), point));
        var byMonth = await SummaryAsync(client, "2026-12-15", "2027-03-05");
        Assert.Collection(byMonth.CashFlow,
            point => Assert.Equal(new CashFlowPoint(new(2026, 12, 15), new(2026, 12, 31), 0m, 20.17m), point),
            point => Assert.Equal(new CashFlowPoint(new(2027, 1, 1), new(2027, 1, 31), 0m, 50m), point),
            point => Assert.Equal(new CashFlowPoint(new(2027, 2, 1), new(2027, 2, 28), 0m, 0m), point),
            point => Assert.Equal(new CashFlowPoint(new(2027, 3, 1), new(2027, 3, 5), 0m, 0m), point));

        var edited = await ReadAsync<TransactionResponse>(await client.PutAsJsonAsync($"/api/transactions/{expense.Id}",
            new { categoryId = salary.Id, kind = "Income", date = "2026-12-31", amount = 10.20m }), HttpStatusCode.OK);
        Assert.Equal("Salary", edited.CategoryName);
        Assert.Equal(TransactionKind.Income, edited.Kind);
        Assert.Equal(130.30m, (await SummaryAsync(client, "2026-12-01", "2026-12-31")).Balance);
        await AssertStatusAsync(HttpStatusCode.NoContent, client.DeleteAsync($"/api/transactions/{expense.Id}"));
        Assert.Equal(120.10m, (await SummaryAsync(client, "2026-12-01", "2026-12-31")).Balance);
    }

    [Fact]
    public async Task CategoryAndBudgetRulesHoldThroughChangesAndDeletions()
    {
        using var client = await NewSignedInClientAsync();
        var salary = await CreateCategoryAsync(client, "Salary", TransactionKind.Income);
        var food = await CreateCategoryAsync(client, "Food", TransactionKind.Expense);
        await AssertStatusAsync(HttpStatusCode.Conflict, client.PostAsJsonAsync("/api/categories",
            new { name = " food ", kind = "Expense" }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/budgets",
            new { categoryId = salary.Id, month = "2026-12-01", limit = 100m }));
        await AssertStatusAsync(HttpStatusCode.BadRequest, client.PostAsJsonAsync("/api/budgets",
            new { categoryId = food.Id, month = "2026-12-02", limit = 100m }));
        var budget = await CreateBudgetAsync(client, food, "2026-12-01", 100m);
        Assert.Equal(0m, budget.Spent);
        await AssertStatusAsync(HttpStatusCode.Conflict, client.PostAsJsonAsync("/api/budgets",
            new { categoryId = food.Id, month = "2026-12-01", limit = 150m }));
        var expense = await CreateTransactionAsync(client, food, "2026-12-31", 125m);
        await CreateTransactionAsync(client, food, "2027-01-01", 15m);
        var list = await ReadAsync<PageResult<BudgetResponse>>(await client.GetAsync("/api/budgets?month=2026-12-01"), HttpStatusCode.OK);
        var progress = Assert.Single(list.Items);
        Assert.Equal(125m, progress.Spent);
        Assert.Equal(-25m, progress.Remaining);
        Assert.Equal(125m, progress.UsedPercentage);
        await AssertStatusAsync(HttpStatusCode.Conflict, client.DeleteAsync($"/api/categories/{food.Id}"));

        var renamed = await ReadAsync<CategoryResponse>(await client.PutAsJsonAsync($"/api/categories/{food.Id}",
            new { name = "Groceries" }), HttpStatusCode.OK);
        Assert.Equal("Groceries", renamed.Name);
        var edited = await ReadAsync<BudgetResponse>(await client.PutAsJsonAsync($"/api/budgets/{budget.Id}",
            new { categoryId = food.Id, month = "2026-12-01", limit = 250m }), HttpStatusCode.OK);
        Assert.Equal("Groceries", edited.CategoryName);
        Assert.Equal(50m, edited.UsedPercentage);
        await AssertStatusAsync(HttpStatusCode.NoContent, client.DeleteAsync($"/api/transactions/{expense.Id}"));
        var afterDeletion = await ReadAsync<BudgetResponse>(
            await client.GetAsync($"/api/budgets/{budget.Id}"), HttpStatusCode.OK);
        Assert.Equal(0m, afterDeletion.Spent);
        await AssertStatusAsync(HttpStatusCode.NoContent, client.DeleteAsync($"/api/budgets/{budget.Id}"));
        await AssertStatusAsync(HttpStatusCode.NoContent, client.DeleteAsync($"/api/categories/{salary.Id}"));
    }

    [Fact]
    public async Task AccountDeletionRemovesOwnedRecordsAndInvalidatesExistingTokens()
    {
        using var client = await NewSignedInClientAsync();
        var account = await ReadAsync<UserResponse>(await client.GetAsync("/api/users/me"), HttpStatusCode.OK);
        var category = await CreateCategoryAsync(client, "Delete me", TransactionKind.Expense);
        await CreateTransactionAsync(client, category, "2026-12-07", 10m);
        await CreateBudgetAsync(client, category, "2026-12-01", 50m);
        using var delete = new HttpRequestMessage(HttpMethod.Delete, "/api/users/me")
        {
            Content = JsonContent.Create(new { currentPassword = Password })
        };
        await AssertStatusAsync(HttpStatusCode.NoContent, client.SendAsync(delete));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.GetAsync("/api/users/me"));

        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var verify = new NpgsqlCommand("""
            SELECT (SELECT count(*) FROM users WHERE "Id" = @id)
                 + (SELECT count(*) FROM categories WHERE "UserId" = @id)
                 + (SELECT count(*) FROM transactions WHERE "UserId" = @id)
                 + (SELECT count(*) FROM budgets WHERE "UserId" = @id)
            """, connection);
        verify.Parameters.AddWithValue("id", account.Id);
        Assert.Equal(0L, Assert.IsType<long>(await verify.ExecuteScalarAsync()));
    }

    [Fact]
    public async Task CredentialRequestsAreRateLimitedWithProblemDetails()
    {
        await using var app = fixture.BuildFactory(credentialPermitLimit: 2);
        using var client = ApiFixture.CreateClient(app);
        var credentials = new { email = NewEmail(), password = Password };
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.PostAsJsonAsync("/api/auth/login", credentials));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.PostAsJsonAsync("/api/auth/login", credentials));
        using var rejected = await client.PostAsJsonAsync("/api/auth/login", credentials);
        Assert.Equal(HttpStatusCode.TooManyRequests, rejected.StatusCode);
        Assert.Equal("application/problem+json", rejected.Content.Headers.ContentType?.MediaType);
        Assert.NotNull(rejected.Headers.RetryAfter);
    }

    [Fact]
    public async Task DevelopmentServesOpenApiAndSeedsDemoOnlyOnce()
    {
        await using var first = fixture.BuildFactory("Development", demo: true);
        using var client = ApiFixture.CreateClient(first);
        await AssertStatusAsync(HttpStatusCode.OK, client.GetAsync("/"));
        await AssertStatusAsync(HttpStatusCode.OK, client.GetAsync("/health/ready"));
        var swagger = await ReadAsync<JsonElement>(await client.GetAsync("/swagger/v1/swagger.json"), HttpStatusCode.OK);
        Assert.True(swagger.GetProperty("paths").TryGetProperty("/api/transactions", out _));
        var demo = await SignInAsync(client, "demo@financetracker.example", ApiFixture.DemoPassword);
        SetToken(client, demo.AccessToken);
        var original = await ReadAsync<PageResult<TransactionResponse>>(await client.GetAsync("/api/transactions"), HttpStatusCode.OK);
        Assert.True(original.TotalCount > 0);

        await using var second = fixture.BuildFactory("Development", demo: true);
        using var restarted = ApiFixture.CreateClient(second);
        var afterRestart = await SignInAsync(restarted, "demo@financetracker.example", ApiFixture.DemoPassword);
        Assert.Equal(demo.User.Id, afterRestart.User.Id);
        SetToken(restarted, afterRestart.AccessToken);
        var seeded = await ReadAsync<PageResult<TransactionResponse>>(await restarted.GetAsync("/api/transactions"), HttpStatusCode.OK);
        Assert.Equal(original.TotalCount, seeded.TotalCount);
    }

    [Fact]
    public async Task ProductionDemosHaveIndependentDataAndCanBeDiscarded()
    {
        await using var app = fixture.BuildFactory("Production");
        using var first = ApiFixture.CreateClient(app);
        using var second = ApiFixture.CreateClient(app);
        var guest = await StartDemoAsync(first);
        var other = await StartDemoAsync(second);
        Assert.True(guest.User.IsGuest);
        Assert.NotEqual(guest.User.Id, other.User.Id);

        var date = DateOnly.FromDateTime(guest.User.CreatedAt.UtcDateTime);
        var from = new DateOnly(date.Year, date.Month, 1);
        foreach (var month in new[] { from.AddMonths(-1), from })
        {
            var lastDay = month.AddMonths(1).AddDays(-1);
            var summary = await SummaryAsync(first, $"{month:yyyy-MM-dd}", $"{lastDay:yyyy-MM-dd}");
            Assert.Equal(month, summary.CashFlow.First().From);
            Assert.Equal(lastDay, summary.CashFlow.Last().To);
            Assert.All(summary.CashFlow, point => Assert.True(point.Expense > 0));
            Assert.True(summary.CashFlow.Count(point => point.Income > 0) >= 3);
            Assert.Equal(summary.Income, summary.CashFlow.Sum(point => point.Income));
            Assert.Equal(summary.Expense, summary.CashFlow.Sum(point => point.Expense));
        }

        var budgets = await ReadAsync<PageResult<BudgetResponse>>(
            await first.GetAsync($"/api/budgets?month={from:yyyy-MM-dd}"), HttpStatusCode.OK);
        Assert.Contains(budgets.Items, budget => budget.Spent > budget.Limit);

        var category = await CreateCategoryAsync(first, "Guest edit", TransactionKind.Expense);
        await AssertStatusAsync(HttpStatusCode.NotFound, second.DeleteAsync($"/api/categories/{category.Id}"));
        await AssertStatusAsync(HttpStatusCode.NoContent, first.DeleteAsync("/api/demo"));
        await AssertStatusAsync(HttpStatusCode.Unauthorized, first.GetAsync("/api/users/me"));
        await AssertStatusAsync(HttpStatusCode.OK, second.GetAsync("/api/users/me"));
    }

    [Fact]
    public async Task GuestsCannotSignInWithPasswordsOrChangeCredentials()
    {
        using var client = ApiFixture.CreateClient(fixture.Factory);
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.DeleteAsync("/api/demo"));
        var guest = await StartDemoAsync(client);
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.PostAsJsonAsync("/api/auth/login",
            new { email = guest.User.Email, password = Password }));
        await AssertStatusAsync(HttpStatusCode.Forbidden, client.PutAsJsonAsync("/api/users/me/password",
            new { currentPassword = Password, newPassword = "new-guest-password" }));
        await AssertStatusAsync(HttpStatusCode.Forbidden, client.PutAsJsonAsync("/api/users/me",
            new { currentPassword = Password, displayName = "Test", email = NewEmail() }));

        using var regular = await NewSignedInClientAsync();
        await AssertStatusAsync(HttpStatusCode.NotFound, regular.DeleteAsync("/api/demo"));
        await AssertStatusAsync(HttpStatusCode.OK, regular.GetAsync("/api/users/me"));
    }

    [Fact]
    public async Task ExpiredDemosLoseAccessAndAreRemovedOnNextVisit()
    {
        using var client = ApiFixture.CreateClient(fixture.Factory);
        var guest = await StartDemoAsync(client);
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var expire = new NpgsqlCommand(
            """UPDATE users SET "DemoExpiresAt" = NOW() - INTERVAL '1 minute' WHERE "Id" = @id""", connection);
        expire.Parameters.AddWithValue("id", guest.User.Id);
        Assert.Equal(1, await expire.ExecuteNonQueryAsync());
        await AssertStatusAsync(HttpStatusCode.Unauthorized, client.GetAsync("/api/categories"));
        await StartDemoAsync(client);
        await using var check = new NpgsqlCommand(
            """SELECT EXISTS (SELECT 1 FROM users WHERE "Id" = @id)""", connection);
        check.Parameters.AddWithValue("id", guest.User.Id);
        Assert.False((bool)(await check.ExecuteScalarAsync())!);
    }

    private static async Task<LoginResponse> StartDemoAsync(HttpClient client)
    {
        var session = await ReadAsync<LoginResponse>(await client.PostAsync("/api/demo", null), HttpStatusCode.OK);
        SetToken(client, session.AccessToken);
        return session;
    }

    private async Task<HttpClient> NewSignedInClientAsync()
    {
        var client = ApiFixture.CreateClient(fixture.Factory);
        var email = NewEmail();
        await RegisterAsync(client, email);
        SetToken(client, (await SignInAsync(client, email)).AccessToken);
        return client;
    }

    private async Task<string> ReadStoredHashAsync(Guid id)
    {
        await using var connection = new NpgsqlConnection(fixture.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand("""SELECT "PasswordHash" FROM users WHERE "Id" = @id""", connection);
        command.Parameters.AddWithValue("id", id);
        var hash = Assert.IsType<string>(await command.ExecuteScalarAsync());
        Assert.True(Convert.FromBase64String(hash).Length > 32);
        return hash;
    }

    private static string NewEmail() => $"{Guid.NewGuid():N}@financetracker.example";

    private static async Task<UserResponse> RegisterAsync(HttpClient client, string email) =>
        await ReadAsync<UserResponse>(await client.PostAsJsonAsync("/api/auth/register",
            new { displayName = "Test user", email, password = Password }), HttpStatusCode.Created);

    private static async Task<LoginResponse> SignInAsync(HttpClient client, string email, string password = Password) =>
        await ReadAsync<LoginResponse>(await client.PostAsJsonAsync("/api/auth/login", new { email, password }), HttpStatusCode.OK);

    private static void SetToken(HttpClient client, string token) =>
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

    private static async Task<CategoryResponse> CreateCategoryAsync(HttpClient client, string name, TransactionKind kind) =>
        await ReadAsync<CategoryResponse>(await client.PostAsJsonAsync("/api/categories", new { name, kind }, Json), HttpStatusCode.Created);

    private static async Task<TransactionResponse> CreateTransactionAsync(
        HttpClient client, CategoryResponse category, string date, decimal amount) =>
        await ReadAsync<TransactionResponse>(await client.PostAsJsonAsync("/api/transactions",
            new { categoryId = category.Id, kind = category.Kind, date, amount }, Json), HttpStatusCode.Created);

    private static async Task<BudgetResponse> CreateBudgetAsync(HttpClient client, CategoryResponse category, string month, decimal limit) =>
        await ReadAsync<BudgetResponse>(await client.PostAsJsonAsync("/api/budgets",
            new { categoryId = category.Id, month, limit }), HttpStatusCode.Created);

    private static async Task<SummaryResponse> SummaryAsync(HttpClient client, string from, string to) =>
        await ReadAsync<SummaryResponse>(await client.GetAsync($"/api/reports/summary?from={from}&to={to}"), HttpStatusCode.OK);

    private static async Task AssertStatusAsync(HttpStatusCode expected, Task<HttpResponseMessage> responseTask)
    {
        using var response = await responseTask;
        Assert.Equal(expected, response.StatusCode);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, HttpStatusCode expected)
    {
        using (response)
        {
            Assert.Equal(expected, response.StatusCode);
            return (await response.Content.ReadFromJsonAsync<T>(Json))!;
        }
    }
}
