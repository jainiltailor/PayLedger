using System.Net;
using System.Net.Http.Json;
using PayLedger.Api.Idempotency;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Failures;

// A transfer is all or nothing: a crash part-way through leaves no trace, and a crash after the commit
// loses nothing, because a retry with the same key gets the saved result.
public class AllOrNothingTests(SqlServerFixture database) : FailureTestBase(database)
{
    [Theory]
    [InlineData(FailurePoint.AfterBalances)]
    [InlineData(FailurePoint.BeforeCommit)]
    public async Task A_failure_before_the_commit_saves_nothing_and_the_retry_moves_the_money_once(string point)
    {
        var from = await OpenAccountAsync(deposit: "50.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();
        var before = await CountsAsync();
        await using var failing = FailingApi(point);

        var failed = await TransferAsync(from, to, "20.00", key: key, client: failing.CreateClient());

        Assert.Equal(HttpStatusCode.InternalServerError, failed.StatusCode);
        Assert.Equal(before, await CountsAsync());
        Assert.Equal((new Money(5000), Money.Zero), (await BalanceAsync(from), await BalanceAsync(to)));

        var retried = await TransferAsync(from, to, "20.00", key: key);

        Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
        Assert.False(retried.Headers.Contains(StoredResponse.ReplayedHeader));
        Assert.Equal((new Money(3000), new Money(2000)), (await BalanceAsync(from), await BalanceAsync(to)));
    }

    // The money moved, but the client never heard. Its retry must not move it again.
    [Fact]
    public async Task A_retry_after_a_lost_response_returns_the_saved_result_and_moves_nothing()
    {
        var from = await OpenAccountAsync(deposit: "50.00");
        var to = await OpenAccountAsync();
        var key = Guid.NewGuid().ToString();
        await using var failing = FailingApi(FailurePoint.AfterCommit);

        var lost = await TransferAsync(from, to, "20.00", key: key, client: failing.CreateClient());
        var retried = await TransferAsync(from, to, "20.00", key: key);

        Assert.Equal(HttpStatusCode.InternalServerError, lost.StatusCode);
        Assert.Equal(HttpStatusCode.Created, retried.StatusCode);
        Assert.Equal("true", retried.Headers.GetValues(StoredResponse.ReplayedHeader).Single());
        var transaction = (await retried.Content.ReadFromJsonAsync<TransactionResponse>())!;
        Assert.Equal(TransactionKind.Transfer, transaction.Kind);
        Assert.Equal((new Money(3000), new Money(2000)), (await BalanceAsync(from), await BalanceAsync(to)));
    }
}
