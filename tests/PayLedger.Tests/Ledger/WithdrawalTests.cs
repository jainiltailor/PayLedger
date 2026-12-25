using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Accounts;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Ledger;

public class WithdrawalTests(SqlServerFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task A_withdrawal_takes_from_the_account_and_pays_bank_clearing()
    {
        var code = await OpenAccountAsync(deposit: "100.00");
        var clearingBefore = await BalanceAsync(SystemAccounts.BankClearing.Code);

        var response = await WithdrawAsync(code, "30.25");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        Assert.Equal(TransactionKind.Withdrawal, (await response.Content.ReadFromJsonAsync<TransactionResponse>())!.Kind);
        Assert.Equal(new Money(6975), await BalanceAsync(code));
        Assert.Equal(clearingBefore + new Money(3025), await BalanceAsync(SystemAccounts.BankClearing.Code));
        Assert.Equal(await BalanceAsync(code), await BalanceFromEntriesAsync(code));
    }

    [Fact]
    public async Task The_whole_balance_can_be_withdrawn()
    {
        var code = await OpenAccountAsync(deposit: "10.00");

        Assert.Equal(HttpStatusCode.Created, (await WithdrawAsync(code, "10.00")).StatusCode);
        Assert.Equal(Money.Zero, await BalanceAsync(code));
    }

    [Fact]
    public async Task A_withdrawal_over_the_balance_is_refused_and_nothing_moves()
    {
        var code = await OpenAccountAsync(deposit: "10.00");
        var clearingBefore = await BalanceAsync(SystemAccounts.BankClearing.Code);

        var response = await WithdrawAsync(code, "10.01");

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("The balance is 10.00, so 10.01 can't be withdrawn.", (await response.Content.ReadFromJsonAsync<ProblemDetails>())!.Detail);
        Assert.Equal(new Money(1000), await BalanceAsync(code));
        Assert.Equal(clearingBefore, await BalanceAsync(SystemAccounts.BankClearing.Code));
        Assert.Equal(new Money(1000), await BalanceFromEntriesAsync(code));
    }

    [Fact]
    public async Task Money_can_only_be_paid_out_of_a_customer_account_that_exists()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await WithdrawAsync(UniqueCode(), "1")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await WithdrawAsync(SystemAccounts.BankClearing.Code, "1")).StatusCode);
    }
}
