using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Idempotency;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Idempotency;

// A client may send the same transfer twice: a double click, or a retry after a lost response.
// With the same Idempotency-Key, the money must still move only once.
public class SafeRetryTests(SqlServerFixture database) : ApiTestBase(database)
{
    private Task<int> TransfersFromAsync(string code) =>
        Database.ScalarAsync<int>(
            $"SELECT COUNT(*) FROM ledger.Entries e JOIN ledger.Accounts a ON a.Id = e.AccountId JOIN ledger.Transactions t ON t.Id = e.TransactionId WHERE a.Code = '{code}' AND t.Kind = 'Transfer'");

    [Fact]
    public async Task A_write_without_an_idempotency_key_is_refused()
    {
        var from = await OpenAccountAsync(deposit: "10.00");
        var to = await OpenAccountAsync();

        var response = await Client.PostAsJsonAsync("/transfers", new { from, to, amount = "1.00", description = "No key" });

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(IdempotentWriter.Header, (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys);
        Assert.Equal(new Money(1000), await BalanceAsync(from));
    }

    // A double click: twenty copies arrive at the same moment, before any of them has finished.
    [Fact]
    public async Task Twenty_copies_at_the_same_moment_move_the_money_once()
    {
        var from = await OpenAccountAsync(deposit: "100.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();
        using var gate = new SemaphoreSlim(0);

        var sends = Enumerable.Range(0, 20).Select(async _ =>
        {
            await gate.WaitAsync();
            return await TransferAsync(from, to, "7.00", key: key);
        }).ToList();
        gate.Release(20);
        var responses = await Task.WhenAll(sends);

        Assert.All(responses, r => Assert.Equal(HttpStatusCode.Created, r.StatusCode));
        Assert.Equal(19, responses.Count(r => r.Headers.Contains(StoredResponse.ReplayedHeader)));
        var ids = await Task.WhenAll(responses.Select(async r => (await r.Content.ReadFromJsonAsync<TransactionResponse>())!.Id));
        Assert.Single(ids.Distinct());
        Assert.Equal(1, await TransfersFromAsync(from));
        Assert.Equal((new Money(9300), new Money(700)), (await BalanceAsync(from), await BalanceAsync(to)));
    }

    // A refusal saves nothing, not even the key, so the same request can succeed once the money is there.
    [Fact]
    public async Task A_refused_request_can_be_retried_with_the_same_key_once_the_problem_is_fixed()
    {
        var from = await OpenAccountAsync(deposit: "5.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();

        var refused = await TransferAsync(from, to, "8.00", key: key);
        (await DepositAsync(from, "5.00")).EnsureSuccessStatusCode();
        var retried = await TransferAsync(from, to, "8.00", key: key);

        Assert.Equal(HttpStatusCode.Conflict, refused.StatusCode);
        Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
        Assert.False(retried.Headers.Contains(StoredResponse.ReplayedHeader));
        Assert.Equal((new Money(200), new Money(800)), (await BalanceAsync(from), await BalanceAsync(to)));
    }
}
