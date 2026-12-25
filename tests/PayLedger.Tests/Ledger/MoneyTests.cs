using PayLedger.Api.Ledger;

namespace PayLedger.Tests.Ledger;

public class MoneyTests
{
    [Theory]
    [InlineData(1050, "10.50")]
    [InlineData(5, "0.05")]
    [InlineData(0, "0.00")]
    [InlineData(-1234, "-12.34")]
    [InlineData(-7, "-0.07")]
    [InlineData(100_000_000_000, "1000000000.00")]
    public void Money_is_shown_as_pounds_with_two_decimal_places(long pence, string expected)
    {
        Assert.Equal(expected, new Money(pence).ToString());
    }

    [Fact]
    public void Ten_pence_and_twenty_pence_make_exactly_thirty_pence()
    {
        Assert.Equal(new Money(30), new Money(10) + new Money(20));
    }

    [Fact]
    public void Overflow_fails_loudly_instead_of_wrapping_round()
    {
        Assert.Throws<OverflowException>(() => new Money(long.MaxValue) + new Money(1));
    }
}
