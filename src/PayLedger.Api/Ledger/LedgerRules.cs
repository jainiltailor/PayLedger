namespace PayLedger.Api.Ledger;

// The C# side of the balancing rule. The trigger on ledger.Entries checks the same thing in the database.
public static class LedgerRules
{
    public const int MaxDescriptionLength = 200;

    public static string? Check(NewTransaction transaction)
    {
        if (string.IsNullOrWhiteSpace(transaction.Description) || transaction.Description.Length > MaxDescriptionLength)
        {
            return $"A transaction needs a description of 1 to {MaxDescriptionLength} characters.";
        }

        if (transaction.Entries.Count < 2)
        {
            return "A transaction needs at least two entries.";
        }

        if (transaction.Entries.Any(e => e.Amount == Money.Zero))
        {
            return "An entry can't be zero.";
        }

        var total = transaction.Entries.Aggregate(Money.Zero, (sum, e) => sum + e.Amount);
        return total == Money.Zero ? null : $"The entries sum to {total}, not 0.00: money would be created or lost.";
    }
}
