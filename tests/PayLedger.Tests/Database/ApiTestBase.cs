using System.Net.Http.Json;
using PayLedger.Api.Ledger;

namespace PayLedger.Tests.Database;

// Base for tests that go through the API to the shared SQL Server. Nothing is deleted between
// tests (the ledger is append-only), so each test uses its own account codes from UniqueCode.
[Collection(SqlServerCollection.Name)]
public abstract class ApiTestBase(SqlServerFixture database)
{
    protected SqlServerFixture Database { get; } = database;

    protected HttpClient Client { get; } = database.CreateClient();

    protected static string UniqueCode(string prefix = "ACC") =>
        $"{prefix}-{Guid.NewGuid().ToString("N")[..10].ToUpperInvariant()}";

    protected async Task<string> OpenAccountAsync(string? deposit = null)
    {
        var code = UniqueCode();
        (await Client.PostAsJsonAsync("/accounts", new { code, name = "Test account" })).EnsureSuccessStatusCode();
        if (deposit is not null)
        {
            (await DepositAsync(code, deposit)).EnsureSuccessStatusCode();
        }

        return code;
    }

    protected virtual Task<HttpResponseMessage> DepositAsync(string code, string amount, string description = "Test deposit") =>
        Client.PostAsJsonAsync($"/accounts/{code}/deposits", new { amount, description });

    protected virtual Task<HttpResponseMessage> WithdrawAsync(string code, string amount, string description = "Test withdrawal") =>
        Client.PostAsJsonAsync($"/accounts/{code}/withdrawals", new { amount, description });

    protected virtual Task<HttpResponseMessage> TransferAsync(string from, string to, string amount, string description = "Test transfer") =>
        Client.PostAsJsonAsync("/transfers", new { from, to, amount, description });

    protected async Task<Money> BalanceAsync(string code) =>
        new((await Client.GetFromJsonAsync<BalanceResponse>($"/accounts/{code}/balance"))!.BalancePence);

    // The balance worked out from the entries, the ledger's truth, straight from SQL.
    protected async Task<Money> BalanceFromEntriesAsync(string code) =>
        new(await Database.ScalarAsync<long>(
            $"SELECT COALESCE(SUM(e.AmountPence), 0) FROM ledger.Entries e JOIN ledger.Accounts a ON a.Id = e.AccountId WHERE a.Code = '{code}'"));

    // Every entry ever written, added up. Double-entry bookkeeping keeps this at exactly 0.00.
    protected async Task<Money> LedgerTotalAsync() =>
        new(await Database.ScalarAsync<long>("SELECT COALESCE(SUM(AmountPence), 0) FROM ledger.Entries"));
}
