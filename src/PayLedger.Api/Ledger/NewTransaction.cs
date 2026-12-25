namespace PayLedger.Api.Ledger;

public static class TransactionKind
{
    public const string Deposit = "Deposit";
    public const string Withdrawal = "Withdrawal";
    public const string Transfer = "Transfer";
    public const string Reversal = "Reversal";
}

// One line of a transaction: how much an account gains (positive) or loses (negative).
public sealed record EntryLine(int AccountId, Money Amount);

public sealed record NewTransaction(string Kind, string Description, IReadOnlyList<EntryLine> Entries);

public sealed class UnbalancedTransactionException(string message) : Exception(message);
