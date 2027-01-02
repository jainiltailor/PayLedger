using PayLedger.Api.Ledger;

namespace PayLedger.Tests.Ledger;

public class BalanceRulesTests
{
    [Theory]
    [InlineData(1000, 1)]
    [InlineData(1000, 999)]
    [InlineData(1000, 1000)]
    public void A_withdrawal_up_to_the_balance_is_allowed(long balance, long amount)
    {
        Assert.Null(BalanceRules.CheckWithdrawal(new Money(balance), new Money(amount)));
    }

    [Theory]
    [InlineData(1000, 1001, "The balance is 10.00, so 10.01 can't be withdrawn.")]
    [InlineData(0, 1, "The balance is 0.00, so 0.01 can't be withdrawn.")]
    public void A_withdrawal_over_the_balance_is_refused_with_the_reason(long balance, long amount, string reason)
    {
        Assert.Equal(reason, BalanceRules.CheckWithdrawal(new Money(balance), new Money(amount)));
    }

    [Fact]
    public void A_transfer_up_to_the_balance_is_allowed()
    {
        Assert.Null(BalanceRules.CheckTransfer("ACC-1", new Money(500), new Money(500)));
    }

    [Fact]
    public void A_transfer_over_the_balance_is_refused_with_the_reason()
    {
        Assert.Equal(
            "Not enough funds: ACC-1 has 5.00, so 5.01 can't be transferred.",
            BalanceRules.CheckTransfer("ACC-1", new Money(500), new Money(501)));
    }
}
