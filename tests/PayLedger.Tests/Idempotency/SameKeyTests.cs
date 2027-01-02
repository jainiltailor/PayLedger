using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Idempotency;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Idempotency;

// JK's part of task 7: the same key sent twice, then with a different request.
public class SameKeyTests(SqlServerFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task The_same_request_sent_twice_moves_the_money_once_and_returns_the_same_result()
    {
        var from = await OpenAccountAsync(deposit: "50.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();

        var first = await TransferAsync(from, to, "20.00", key: key);
        var second = await TransferAsync(from, to, "20.00", key: key);

        Assert.Equal((HttpStatusCode.Created, HttpStatusCode.Created), (first.StatusCode, second.StatusCode));
        Assert.False(first.Headers.Contains(StoredResponse.ReplayedHeader));
        Assert.Equal("true", second.Headers.GetValues(StoredResponse.ReplayedHeader).Single());
        Assert.Equal(first.Headers.Location, second.Headers.Location);
        Assert.Equal(await first.Content.ReadAsStringAsync(), await second.Content.ReadAsStringAsync());
        Assert.Equal((new Money(3000), new Money(2000)), (await BalanceAsync(from), await BalanceAsync(to)));
    }

    [Fact]
    public async Task The_same_key_with_a_different_request_is_refused_and_moves_nothing()
    {
        var from = await OpenAccountAsync(deposit: "50.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();
        (await TransferAsync(from, to, "20.00", key: key)).EnsureSuccessStatusCode();

        var different = await TransferAsync(from, to, "25.00", key: key);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, different.StatusCode);
        Assert.Equal("Idempotency key reused", (await different.Content.ReadFromJsonAsync<ProblemDetails>())!.Title);
        Assert.Equal((new Money(3000), new Money(2000)), (await BalanceAsync(from), await BalanceAsync(to)));
    }

    // A key belongs to one request, whatever endpoint it was first used on.
    [Fact]
    public async Task A_key_used_for_a_deposit_cannot_be_reused_for_a_withdrawal()
    {
        var code = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();
        (await DepositAsync(code, "10.00", "Same words", key)).EnsureSuccessStatusCode();

        var withdrawal = await WithdrawAsync(code, "10.00", "Same words", key);

        Assert.Equal(HttpStatusCode.UnprocessableEntity, withdrawal.StatusCode);
        Assert.Equal(new Money(1000), await BalanceAsync(code));
    }
}
