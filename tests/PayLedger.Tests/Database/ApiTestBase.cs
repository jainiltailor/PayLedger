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

    // Sends a write with an Idempotency-Key: a new one each time unless the test gives its own.
    protected Task<HttpResponseMessage> PostAsync(string path, object body, string? idempotencyKey = null, HttpClient? client = null)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, path) { Content = JsonContent.Create(body) };
        request.Headers.Add("Idempotency-Key", idempotencyKey ?? Guid.NewGuid().ToString());
        return (client ?? Client).SendAsync(request);
    }

    protected Task<HttpResponseMessage> DepositAsync(string code, string amount, string description = "Test deposit", string? key = null) =>
        PostAsync($"/accounts/{code}/deposits", new { amount, description }, key);

    protected Task<HttpResponseMessage> WithdrawAsync(string code, string amount, string description = "Test withdrawal", string? key = null) =>
        PostAsync($"/accounts/{code}/withdrawals", new { amount, description }, key);

    protected Task<HttpResponseMessage> TransferAsync(string from, string to, string amount, string description = "Test transfer", string? key = null, HttpClient? client = null) =>
        PostAsync("/transfers", new { from, to, amount, description }, key, client);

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
