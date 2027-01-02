using System.Net;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Concurrency;

// The project's main promises under load: no overdraft and no failures when many requests hit the
// same accounts at the same moment. Every request goes through the whole API to a real SQL Server.
public class ConcurrencyTests(SqlServerFixture database) : ApiTestBase(database)
{
    private record Outcome(int Created, int Refused, int Errors);

    private static Outcome Count(HttpResponseMessage[] responses) => new(
        Created: responses.Count(r => r.StatusCode == HttpStatusCode.Created),
        Refused: responses.Count(r => r.StatusCode == HttpStatusCode.Conflict),
        Errors: responses.Count(r => r.StatusCode is not (HttpStatusCode.Created or HttpStatusCode.Conflict)));

    // Every request is created first and released together, so they really arrive at the same moment.
    private static async Task<HttpResponseMessage[]> AllAtOnceAsync(IEnumerable<Func<Task<HttpResponseMessage>>> sends)
    {
        using var start = new SemaphoreSlim(0);
        var requests = sends.Select(async send =>
        {
            await start.WaitAsync();
            return await send();
        }).ToList();

        start.Release(requests.Count);
        return await Task.WhenAll(requests);
    }

    [Fact]
    public async Task Five_hundred_transfers_of_one_pound_from_one_hundred_pounds_give_exactly_one_hundred()
    {
        var from = await OpenAccountAsync(deposit: "100.00");
        var to = await OpenAccountAsync();

        var responses = await AllAtOnceAsync(Enumerable.Range(0, 500).Select(_ => (Func<Task<HttpResponseMessage>>)(() => TransferAsync(from, to, "1.00"))));

        Assert.Equal(new Outcome(Created: 100, Refused: 400, Errors: 0), Count(responses));
        Assert.Equal((Money.Zero, new Money(10000)), (await BalanceAsync(from), await BalanceAsync(to)));
        Assert.Equal((Money.Zero, new Money(10000)), (await BalanceFromEntriesAsync(from), await BalanceFromEntriesAsync(to)));
        Assert.Equal(Money.Zero, await LedgerTotalAsync());
    }

    // 100 transfers each way between the same two accounts, all at once. Without a fixed lock order,
    // A-to-B and B-to-A transfers each hold one account and wait for the other: a deadlock.
    [Fact]
    public async Task Two_hundred_opposing_transfers_at_once_all_succeed_and_no_money_is_lost()
    {
        var a = await OpenAccountAsync(deposit: "1000.00");
        var b = await OpenAccountAsync(deposit: "1000.00");

        var sends = Enumerable.Range(0, 200).Select(i => (Func<Task<HttpResponseMessage>>)(() =>
            i % 2 == 0 ? TransferAsync(a, b, "1.00") : TransferAsync(b, a, "1.00")));
        var responses = await AllAtOnceAsync(sends);

        Assert.Equal(new Outcome(Created: 200, Refused: 0, Errors: 0), Count(responses));
        Assert.Equal((new Money(100000), new Money(100000)), (await BalanceAsync(a), await BalanceAsync(b)));
        Assert.Equal(Money.Zero, await LedgerTotalAsync());
    }

    // Withdrawals of different sizes fight over the last pounds; the account never goes below zero.
    [Fact]
    public async Task Withdrawals_at_the_same_moment_never_take_more_than_the_balance()
    {
        var code = await OpenAccountAsync(deposit: "100.00");
        var amounts = Enumerable.Range(0, 100).Select(i => (i % 5) + 1).ToList();

        var responses = await AllAtOnceAsync(amounts.Select(a => (Func<Task<HttpResponseMessage>>)(() => WithdrawAsync(code, a.ToString()))));

        var outcome = Count(responses);
        var withdrawn = responses.Zip(amounts).Where(r => r.First.StatusCode == HttpStatusCode.Created).Sum(r => r.Second * 100L);
        Assert.Equal(0, outcome.Errors);
        Assert.InRange(withdrawn, 9600, 10000);
        Assert.Equal(new Money(10000 - withdrawn), await BalanceAsync(code));
        Assert.Equal(await BalanceAsync(code), await BalanceFromEntriesAsync(code));
    }
}
