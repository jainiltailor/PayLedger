using PayLedger.Api.Ledger;

namespace PayLedger.Tests.Ledger;

public class MoneyRulesTests
{
    [Theory]
    [InlineData("10.50", 1050)]
    [InlineData("10.5", 1050)]
    [InlineData("10", 1000)]
    [InlineData("0.01", 1)]
    [InlineData("007.25", 725)]
    [InlineData("1000000000.00", 100_000_000_000)]
    public void Valid_amounts_become_whole_pence(string text, long pence)
    {
        Assert.True(MoneyRules.TryParseAmount(text, out var amount, out var error), error);
        Assert.Equal(new Money(pence), amount);
    }

    [Theory]
    [InlineData("0", "more than zero")]
    [InlineData("0.00", "more than zero")]
    [InlineData("-5", "positive")]
    [InlineData("-0.01", "positive")]
    [InlineData("10.005", "two decimal places")]
    [InlineData("0.001", "two decimal places")]
    [InlineData("1000000000.01", "can't be more than")]
    [InlineData("abc", "positive")]
    [InlineData(" 10", "positive")]
    [InlineData("1,000", "positive")]
    [InlineData("1e3", "positive")]
    [InlineData("10.", "positive")]
    [InlineData("", "required")]
    [InlineData(null, "required")]
    public void Zero_negative_part_penny_and_badly_written_amounts_are_rejected(string? text, string reason)
    {
        Assert.False(MoneyRules.TryParseAmount(text, out var amount, out var error));
        Assert.Equal(Money.Zero, amount);
        Assert.Contains(reason, error);
    }
}
