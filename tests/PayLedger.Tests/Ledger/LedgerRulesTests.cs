using PayLedger.Api.Ledger;

namespace PayLedger.Tests.Ledger;

public class LedgerRulesTests
{
    private static NewTransaction With(params long[] amounts) =>
        new(TransactionKind.Transfer, "Test", amounts.Select((a, i) => new EntryLine(i + 1, new Money(a))).ToList());

    [Fact]
    public void Entries_that_sum_to_zero_are_balanced()
    {
        Assert.Null(LedgerRules.Check(With(1050, -1050)));
        Assert.Null(LedgerRules.Check(With(1000, 50, -1050)));
    }

    [Fact]
    public void Entries_that_do_not_sum_to_zero_are_refused()
    {
        Assert.Contains("sum to 0.01", LedgerRules.Check(With(1050, -1049)));
    }

    [Fact]
    public void A_transaction_needs_two_entries_and_none_can_be_zero()
    {
        Assert.Contains("two entries", LedgerRules.Check(With(0)));
        Assert.Contains("zero", LedgerRules.Check(With(0, 0)));
    }

    [Fact]
    public void A_transaction_needs_a_description()
    {
        Assert.Contains("description", LedgerRules.Check(With(1, -1) with { Description = " " }));
    }
}
