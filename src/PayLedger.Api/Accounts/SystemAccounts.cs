namespace PayLedger.Api.Accounts;

public sealed record SystemAccount(string Code, string Name);

// The accounts that belong to PayLedger itself, not to a customer. Money enters and leaves the
// ledger only through these, so every penny in a customer account has a matching entry here.
// Codes start with SYS-, which customer account codes may not, so the two can never clash.
public static class SystemAccounts
{
    // The other side of every deposit and withdrawal: money arriving from, or leaving to, the bank.
    // Its balance goes negative as customers deposit, and equals minus the total customers hold.
    public static readonly SystemAccount BankClearing = new("SYS-CLEARING", "Bank clearing");

    public static IReadOnlyList<SystemAccount> All { get; } = [BankClearing];
}
