namespace PayLedger.Api.Ledger;

// JK's part of task 4: a customer can't take out more than they have.
// The database's CHECK constraint enforces the same rule; this one gives the caller a clear reason first.
public static class BalanceRules
{
    public static string? CheckWithdrawal(Money balance, Money amount) =>
        amount <= balance
            ? null
            : $"The balance is {balance}, so {amount} can't be withdrawn.";
}
