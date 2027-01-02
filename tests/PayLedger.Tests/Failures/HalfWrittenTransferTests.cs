using System.Net;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Failures;

// JK's part of task 8: the forced failure goes after the entries are written and before the stored
// balances are updated. That is the worst moment to crash: the entries say the money moved, the
// balances say it didn't. The SQL transaction makes sure neither half is kept.
public class HalfWrittenTransferTests(SqlServerFixture database) : FailureTestBase(database)
{
    [Fact]
    public async Task A_crash_between_the_entries_and_the_balances_keeps_neither()
    {
        var from = await OpenAccountAsync(deposit: "50.00");
        var to = await OpenAccountAsync();
        var before = await CountsAsync();
        await using var failing = FailingApi(FailurePoint.AfterEntries);

        var response = await TransferAsync(from, to, "20.00", client: failing.CreateClient());

        Assert.Equal(HttpStatusCode.InternalServerError, response.StatusCode);
        Assert.Equal(before, await CountsAsync());
        Assert.Equal((new Money(5000), Money.Zero), (await BalanceAsync(from), await BalanceAsync(to)));
        Assert.Equal((new Money(5000), Money.Zero), (await BalanceFromEntriesAsync(from), await BalanceFromEntriesAsync(to)));
        Assert.Equal(Money.Zero, await LedgerTotalAsync());
    }
}
