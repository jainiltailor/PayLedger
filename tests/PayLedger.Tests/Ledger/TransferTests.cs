using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Accounts;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Ledger;

public class TransferTests(SqlServerFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task A_transfer_takes_from_one_account_and_gives_the_same_to_the_other()
    {
        var from = await OpenAccountAsync(deposit: "100.00");
        var to = await OpenAccountAsync(deposit: "5.00");

        var response = await TransferAsync(from, to, "40.10");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transaction = (await response.Content.ReadFromJsonAsync<TransactionResponse>())!;
        Assert.Equal(TransactionKind.Transfer, transaction.Kind);
        Assert.Equal([(from, -4010L), (to, 4010L)], transaction.Entries.Select(e => (e.AccountCode, e.AmountPence)).OrderBy(e => e.AmountPence));
        Assert.Equal((new Money(5990), new Money(4510)), (await BalanceAsync(from), await BalanceAsync(to)));
        Assert.Equal((await BalanceAsync(from), await BalanceAsync(to)), (await BalanceFromEntriesAsync(from), await BalanceFromEntriesAsync(to)));
    }

    [Fact]
    public async Task A_transfer_larger_than_the_balance_is_refused_and_nothing_moves()
    {
        var from = await OpenAccountAsync(deposit: "10.00");
        var to = await OpenAccountAsync();

        var response = await TransferAsync(from, to, "10.01");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal(
            $"Not enough funds: {from} has 10.00, so 10.01 can't be transferred.",
            (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail);
        Assert.Equal((new Money(1000), Money.Zero), (await BalanceAsync(from), await BalanceAsync(to)));
    }

    [Fact]
    public async Task Money_cannot_be_transferred_to_the_same_account()
    {
        var code = await OpenAccountAsync(deposit: "10.00");

        var response = await TransferAsync(code, code.ToLowerInvariant(), "1.00");

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains("to", (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys);
    }

    [Fact]
    public async Task Both_accounts_must_be_customer_accounts_that_exist()
    {
        var code = await OpenAccountAsync(deposit: "10.00");

        Assert.Equal(HttpStatusCode.NotFound, (await TransferAsync(code, UniqueCode(), "1.00")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await TransferAsync(code, SystemAccounts.BankClearing.Code, "1.00")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await TransferAsync(SystemAccounts.BankClearing.Code, code, "1.00")).StatusCode);
        Assert.Equal(new Money(1000), await BalanceAsync(code));
    }
}
