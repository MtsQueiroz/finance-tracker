using FinanceTracker.Api.Domain;

namespace FinanceTracker.Api.Persistence;

internal static class DemoData
{
    public static void AddTo(FinanceDbContext database, UserAccount user)
    {
        var today = DateOnly.FromDateTime(user.CreatedAt.UtcDateTime);
        var month = new DateOnly(today.Year, today.Month, 1);
        var previousMonth = month.AddMonths(-1);
        var salary = NewCategory(user.Id, "Salário", TransactionKind.Income);
        var freelance = NewCategory(user.Id, "Freelance", TransactionKind.Income);
        var housing = NewCategory(user.Id, "Moradia", TransactionKind.Expense);
        var groceries = NewCategory(user.Id, "Alimentação", TransactionKind.Expense);
        var transport = NewCategory(user.Id, "Transporte", TransactionKind.Expense);
        var leisure = NewCategory(user.Id, "Lazer", TransactionKind.Expense);
        database.Categories.AddRange(salary, freelance, housing, groceries, transport, leisure);

        var lastDay = month.AddMonths(1).AddDays(-1);
        database.Transactions.AddRange(
            Entry(salary, month, 2870m, "Pagamento mensal"),
            Entry(housing, month, 1450m, "Aluguel"),
            Entry(groceries, month.AddDays(2), 235.80m, "Supermercado"),
            Entry(transport, month.AddDays(4), 120m, "Recarga de transporte"),
            Entry(leisure, month.AddDays(6), 54m, "Cinema"),
            Entry(housing, month.AddDays(7), 109.90m, "Internet"),
            Entry(freelance, month.AddDays(9), 450m, "Sinal do projeto"),
            Entry(groceries, month.AddDays(11), 119.35m, "Feira"),
            Entry(leisure, month.AddDays(13), 86m, "Jantar com amigos"),
            Entry(transport, month.AddDays(15), 38.50m, "Corrida por aplicativo"),
            Entry(housing, month.AddDays(17), 183.42m, "Conta de luz"),
            Entry(salary, month.AddDays(19), 1580m, "Adiantamento salarial"),
            Entry(groceries, month.AddDays(20), 196.40m, "Compras da semana"),
            Entry(transport, month.AddDays(22), 90m, "Recarga de transporte"),
            Entry(freelance, month.AddDays(24), 675m, "Entrega do projeto"),
            Entry(leisure, month.AddDays(26), 95m, "Show"),
            Entry(groceries, lastDay, 72.60m, "Hortifruti"));

        database.Transactions.AddRange(
            Entry(salary, previousMonth, 2870m, "Pagamento mensal"),
            Entry(housing, previousMonth, 1450m, "Aluguel"),
            Entry(transport, previousMonth.AddDays(1), 110m, "Recarga de transporte"),
            Entry(groceries, previousMonth.AddDays(4), 254.90m, "Supermercado"),
            Entry(housing, previousMonth.AddDays(7), 109.90m, "Internet"),
            Entry(leisure, previousMonth.AddDays(9), 72m, "Teatro"),
            Entry(groceries, previousMonth.AddDays(12), 126m, "Feira"),
            Entry(freelance, previousMonth.AddDays(13), 780m, "Manutenção de site"),
            Entry(housing, previousMonth.AddDays(17), 162.25m, "Conta de luz"),
            Entry(salary, previousMonth.AddDays(19), 1580m, "Adiantamento salarial"),
            Entry(transport, previousMonth.AddDays(20), 100m, "Recarga de transporte"),
            Entry(groceries, previousMonth.AddDays(23), 208.35m, "Compras da semana"),
            Entry(leisure, previousMonth.AddDays(25), 67.50m, "Pizzaria"),
            Entry(transport, month.AddDays(-1), 32.90m, "Táxi"));

        database.Budgets.AddRange(
            NewBudget(groceries, month, 650m),
            NewBudget(transport, month, 260m),
            NewBudget(leisure, month, 150m),
            NewBudget(groceries, previousMonth, 650m));
    }

    private static Category NewCategory(Guid userId, string name, TransactionKind kind) =>
        new() { UserId = userId, Name = name, NormalizedName = name.ToUpperInvariant(), Kind = kind };

    private static FinancialTransaction Entry(Category category, DateOnly date, decimal amount, string description) =>
        new()
        {
            UserId = category.UserId, CategoryId = category.Id, Kind = category.Kind,
            Date = date, Amount = amount, Description = description
        };

    private static MonthlyBudget NewBudget(Category category, DateOnly month, decimal limit) =>
        new() { UserId = category.UserId, CategoryId = category.Id, Month = month, Limit = limit };
}
