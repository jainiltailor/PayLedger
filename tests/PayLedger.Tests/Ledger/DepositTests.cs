using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc;
using PayLedger.Api.Accounts;
using PayLedger.Api.Ledger;
using PayLedger.Tests.Database;

namespace PayLedger.Tests.Ledger;

public class DepositTests(SqlServerFixture database) : ApiTestBase(database)
{
    [Fact]
    public async Task A_deposit_adds_to_the_account_and_takes_the_same_from_bank_clearing()
    {
        var code = await OpenAccountAsync();
        var clearingBefore = await BalanceAsync(SystemAccounts.BankClearing.Code);

        var response = await DepositAsync(code, "25.50");

        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        var transaction = (await response.Content.ReadFromJsonAsync<TransactionResponse>())!;
        Assert.Equal($"/transactions/{transaction.Id}", response.Headers.Location?.OriginalString);
        Assert.Equal(TransactionKind.Deposit, transaction.Kind);
        Assert.Equal(
            [(code, 2550L), (SystemAccounts.BankClearing.Code, -2550L)],
            transaction.Entries.Select(e => (e.AccountCode, e.AmountPence)).OrderByDescending(e => e.AmountPence));
        Assert.Equal(new Money(2550), await BalanceAsync(code));
        Assert.Equal(clearingBefore - new Money(2550), await BalanceAsync(SystemAccounts.BankClearing.Code));
    }

    [Fact]
    public async Task The_stored_balance_equals_the_sum_of_the_entries_and_the_ledger_still_sums_to_zero()
    {
        var code = await OpenAccountAsync();

        foreach (var amount in new[] { "0.01", "10", "99.99", "1000.50" })
        {
            (await DepositAsync(code, amount)).EnsureSuccessStatusCode();
        }

        Assert.Equal(new Money(111050), await BalanceAsync(code));
        Assert.Equal(await BalanceAsync(code), await BalanceFromEntriesAsync(code));
        Assert.Equal(Money.Zero, await LedgerTotalAsync());
    }

    [Fact]
    public async Task A_transaction_can_be_read_back_with_its_entries()
    {
        var code = await OpenAccountAsync();
        var created = (await (await DepositAsync(code, "5.00", "Birthday money")).Content.ReadFromJsonAsync<TransactionResponse>())!;

        var read = await Client.GetFromJsonAsync<TransactionResponse>($"/transactions/{created.Id}");

        Assert.Equal(("Birthday money", 2), (read!.Description, read.Entries.Count));
        Assert.Equal(HttpStatusCode.NotFound, (await Client.GetAsync($"/transactions/{long.MaxValue}")).StatusCode);
    }

    [Theory]
    [InlineData("10.005", "Test", "amount")]
    [InlineData("0", "Test", "amount")]
    [InlineData("10", "", "description")]
    public async Task An_invalid_deposit_is_rejected_and_nothing_moves(string amount, string description, string field)
    {
        var code = await OpenAccountAsync();

        var response = await DepositAsync(code, amount, description);

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        Assert.Contains(field, (await response.Content.ReadFromJsonAsync<ValidationProblemDetails>())!.Errors.Keys);
        Assert.Equal(Money.Zero, await BalanceAsync(code));
    }

    [Fact]
    public async Task Money_can_only_be_paid_into_a_customer_account_that_exists()
    {
        Assert.Equal(HttpStatusCode.NotFound, (await DepositAsync(UniqueCode(), "10")).StatusCode);
        Assert.Equal(HttpStatusCode.UnprocessableEntity, (await DepositAsync(SystemAccounts.BankClearing.Code, "10")).StatusCode);
    }
}
