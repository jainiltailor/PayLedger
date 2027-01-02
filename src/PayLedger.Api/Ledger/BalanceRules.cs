namespace PayLedger.Api.Ledger;

// JK's parts of tasks 4 and 5: a customer can't take out or send more than they have.
// The database's CHECK constraint enforces the same rule; this one gives the caller a clear reason first.
public static class BalanceRules
{
    public static string? CheckWithdrawal(Money balance, Money amount) =>
        amount <= balance
            ? null
            : $"The balance is {balance}, so {amount} can't be withdrawn.";

    // Checked after both balances are locked, so the balance can't change before the entries are written.
    public static string? CheckTransfer(string fromCode, Money fromBalance, Money amount) =>
        amount <= fromBalance
            ? null
            : $"Not enough funds: {fromCode} has {fromBalance}, so {amount} can't be transferred.";
}
