# Finance Tracker

Finance Tracker records income and expenses, tracks spending against monthly budgets, and shows where money came from and went. An ASP.NET Core 10 REST API handles authentication, transactions, and reports. It stores data in PostgreSQL through Entity Framework Core and serves a browser interface in Portuguese and English.

## Features

- Account registration, sign-in, profile updates, password changes, and account deletion.
- Income and expense categories, transaction CRUD, and monthly budgets for expense categories.
- Transaction filters by date, category, and type, with paginated lists.
- Period reports with income, expenses, net balance, totals by category, and a cash-flow chart.
- Budget progress calculated from actual spending in the budget month.
- Browser-based cash-flow chart with amounts in Brazilian reais (BRL).

## Run with Docker Compose

Start Docker Desktop on Windows or use Docker with the Compose plugin on Linux. Run the commands from the directory containing `compose.yaml`. On first setup, copy `.env.example` to `.env` with `Copy-Item .env.example .env` in PowerShell or `cp .env.example .env` in Bash.

Generate a random value for `POSTGRES_PASSWORD` and a Base64-encoded 32-byte key for `JWT_SIGNING_KEY`. In Bash, use `openssl rand -hex 24` and `openssl rand -base64 32`. The PowerShell commands below print the password first and the signing key second. Copy both values into `.env`.

```powershell
$databaseBytes = [byte[]]::new(24)
$signingBytes = [byte[]]::new(32)
$random = [System.Security.Cryptography.RandomNumberGenerator]::Create()
$random.GetBytes($databaseBytes)
$random.GetBytes($signingBytes)
[BitConverter]::ToString($databaseBytes).Replace('-', '').ToLowerInvariant()
[Convert]::ToBase64String($signingBytes)
$random.Dispose()
```

Run the stack once the two values are set.

```sh
docker compose up --build
```

| Surface | Address |
| --- | --- |
| Browser application | [http://localhost:8080](http://localhost:8080) |
| Swagger UI | [http://localhost:8080/swagger](http://localhost:8080/swagger) |
| OpenAPI document | [http://localhost:8080/swagger/v1/swagger.json](http://localhost:8080/swagger/v1/swagger.json) |
| Database readiness | [http://localhost:8080/health/ready](http://localhost:8080/health/ready) |

Open the browser application and choose **Criar conta** (**Create account** in English). Create an income or expense category first, then add a transaction to see it in the overview. Monthly budgets use expense categories.

Compose binds both services to loopback. The API waits for PostgreSQL to become healthy and applies EF Core migrations on startup. PostgreSQL uses a named data volume that persists when you stop the stack with `docker compose down`.

### Try the demo

Choose **Experimentar demonstração** (**Try the demo**) on the sign-in screen. Each click starts a separate guest session with transactions, categories and budgets for two full sample months. The current month includes fictional entries through the last day, even if that date is still ahead. You can edit these records without affecting other visitors. Use fictional data only.

**Exit demo** deletes the guest account and its records. Reloading or closing the tab discards the browser's token. Abandoned sessions expire with the token (30 minutes by default) and are cleaned up when the next demo starts. Guest sessions work in production with the normal database migrations, without a shared password.

### Optional persistent account for local development

To keep the same sample account across sign-ins in Development, set `DEMO_ENABLED=true` and choose a 12–128 character `DEMO_PASSWORD` in `.env` before starting Compose. Sign in as `demo@financetracker.example` with that password. The first startup with this option enabled seeds the current and previous months, including an over-budget category. If the account already exists, use its existing password and select the months originally seeded.

## Run the API from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/en-us/download/dotnet/10.0) and have PostgreSQL 17 available. You can start only the database with `docker compose up -d db` after completing the environment setup above.

Set the configuration for the API process. Replace the example values with the ones from your `.env`. If you changed the exposed PostgreSQL port, use that port in the connection string.

```powershell
$env:ASPNETCORE_ENVIRONMENT = 'Development'
$env:ConnectionStrings__FinanceDb = 'Host=localhost;Port=5432;Database=finance_tracker;Username=finance_tracker;Password=YOUR_POSTGRES_PASSWORD'
$env:Jwt__SigningKey = 'YOUR_BASE64_SIGNING_KEY'
dotnet tool restore
dotnet ef database update --project src/FinanceTracker.Api --startup-project src/FinanceTracker.Api
dotnet run --project src/FinanceTracker.Api --no-launch-profile -- --urls http://localhost:8080
```

In Bash, set the same settings with `export NAME='value'`, then run the same `dotnet` commands. To seed the local demo on native startup, set `Demo__Enabled=true` and `Demo__Password` before running the API. `Database__MigrateOnStartup=true` is an alternative to running `dotnet ef database update` during local development.

## Interface language

Choose **Português** or **English** on the sign-in screen or in the sidebar. The browser remembers your selection. Dates and numbers follow the chosen locale, and amounts are always displayed in BRL. Category names and transaction descriptions are displayed as entered.

## API reference

Set `Authorization: Bearer <accessToken>` on protected requests. In Swagger, call the login endpoint and paste the returned token under **Authorize**. The [HTTP examples](examples/finance-tracker.http) work with the VS Code REST Client extension and can also be used as request templates.

| Method | Path | Behavior |
| --- | --- | --- |
| POST | `/api/demo` | Start an isolated guest session without a request body. Returns the same payload as login with `user.isGuest` set to `true`. |
| DELETE | `/api/demo` | Delete the current guest session and its data using its bearer token. |
| POST | `/api/auth/register` | Create an account with a display name, email, and password. |
| POST | `/api/auth/login` | Return an access token, its expiration, and the user's profile. |
| GET, PUT, DELETE | `/api/users/me` | Read, update, or delete the authenticated account. Updates and deletion require `currentPassword`. |
| PUT | `/api/users/me/password` | Change the password using `currentPassword` and `newPassword`. |
| GET, POST | `/api/categories` | List or create categories. The list accepts `kind`. |
| GET, PUT, DELETE | `/api/categories/{id}` | Read or rename a category, or delete it when unused. |
| GET, POST | `/api/transactions` | List or create income and expenses. Filters are `from`, `to`, `categoryId`, and `kind`. |
| GET, PUT, DELETE | `/api/transactions/{id}` | Read, replace, or delete a transaction. |
| GET, POST | `/api/budgets` | List budgets for a required `month`, or create a budget. |
| GET, PUT, DELETE | `/api/budgets/{id}` | Read, replace, or delete a budget. |
| GET | `/api/reports/summary` | Aggregate an inclusive `from`-`to` period and return the cash-flow intervals. |
| GET | `/health/live`, `/health/ready` | Check the API process and PostgreSQL readiness. |

List endpoints use `page` (default 1) and `pageSize` (default 20, maximum 100). A page returns `items`, `page`, `pageSize`, `totalCount`, and `totalPages`. Dates use `YYYY-MM-DD`. Send the first day of the month for `month`, for example `2026-12-01`. Use `Income` and `Expense` for transaction types. Amounts and limits are positive BRL decimal values with up to two decimal places.

Here is an expense and the report request that includes it. Use a category ID of type `Expense` from your own account.

```http
POST /api/transactions
Authorization: Bearer <accessToken>
Content-Type: application/json

{
  "categoryId": "70455c5b-8b57-48ce-a473-b2e277557245",
  "kind": "Expense",
  "date": "2026-12-07",
  "amount": 84.90,
  "description": "Weekly groceries"
}
```

```http
GET /api/reports/summary?from=2026-12-01&to=2026-12-31
Authorization: Bearer <accessToken>
```

The summary's `cashFlow` field contains chronological intervals with `from`, `to`, `income`, and `expense`. Short selections use individual days or seven-day groups. Longer selections use whole-month groups of up to 12 intervals. The first and last intervals are clipped to the selected dates, and intervals without transactions carry zero totals.

Application errors under `/api` use Problem Details with a `traceId` for log correlation. Validation issues return `400` with an `errors` map. Missing or invalid authentication returns `401`. A missing resource or one owned by another account returns `404`. Duplicate records, concurrent account changes, and attempts to delete a referenced category return `409`. Credential endpoints return `429` with `Retry-After` after the rate limit.

## Architecture and decisions

| Area | Responsibility |
| --- | --- |
| `Features/` | HTTP controllers, request and response contracts, and services grouped by feature. |
| `Domain/` | Entities, transaction types, and rules for amounts, dates, and budget usage. |
| `Persistence/` | EF Core mappings, PostgreSQL migrations, database readiness, and demo data. |
| `Api/` | Authentication setup, error responses, validation, and pagination. |
| `wwwroot/` | Same-origin browser interface using HTML, CSS, and JavaScript. |

Controllers translate requests into service calls. Services scope every financial query to the authenticated account and use the injected EF Core context. Composite foreign keys enforce account ownership and category type for transactions and budgets. Database constraints handle conflicts even when requests run concurrently. Category names are unique per owner and type, and a category's type stays fixed after creation to preserve its financial meaning.

Transactions store a positive `decimal` amount and an explicit direction. PostgreSQL stores it as `numeric(11,2)`. Dates have no time component. The period balance is income minus expenses, and budgets compare actual expense totals with the configured limit. Overspending produces a negative remaining balance and usage above 100%.

ASP.NET Core's versioned password hasher uses a per-password salt and PBKDF2 at 250,000 iterations. JWT access tokens expire after 30 minutes by default. The API validates the account's security stamp on protected requests, so changing the password or deleting the account invalidates old tokens. The browser keeps its token in memory and discards pending requests when the session changes. Credential routes are rate limited per client IP and per API instance.

Swagger and the persistent demo account are available only in Development. Guest sessions cannot change account settings or sign in with a password. In other environments, API requests require HTTPS and connection credentials and the signing key come from external configuration. Configure Kestrel for TLS before exposing the service. A TLS-terminating reverse proxy requires explicit configuration of trusted forwarded headers. See the [ASP.NET Core proxy guidance](https://learn.microsoft.com/en-us/aspnet/core/host-and-deploy/proxy-load-balancer?view=aspnetcore-10.0).

## Tests and continuous integration

On Windows, run `powershell.exe -NoProfile -ExecutionPolicy RemoteSigned -File .\Verify-Local.ps1` from the project directory with Docker Desktop open. The script builds the solution, tests it against disposable PostgreSQL, exercises the Compose application through HTTP, and writes `verification.log`.

```sh
dotnet test tests/FinanceTracker.Tests
dotnet test tests/FinanceTracker.IntegrationTests --filter FullyQualifiedName~ApiContractTests
node --test tests/browser/*.test.mjs
```

The filtered API contract tests exercise the HTTP pipeline and PostgreSQL model without opening a database connection. The JavaScript session regression tests use Node.js 24 and its built-in test runner.

The remaining integration scenarios create and drop their own database and run the committed migration. Point the full integration project at a disposable PostgreSQL instance using a role with permission to create databases. The development Compose service supplies such a role.

```powershell
$env:FINANCE_TRACKER_TEST_POSTGRES = 'Host=localhost;Port=5432;Database=postgres;Username=finance_tracker;Password=YOUR_POSTGRES_PASSWORD'
dotnet test tests/FinanceTracker.IntegrationTests
```

The CI workflow runs the Release build, both xUnit projects, and the JavaScript tests. A second job starts the Docker Compose stack and checks readiness, OpenAPI, sign-in, and the report API with seeded data.
