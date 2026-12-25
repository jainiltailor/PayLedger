using System.Text.RegularExpressions;
using PayLedger.Api.Accounts;

namespace PayLedger.Tests.Accounts;

public partial class SystemAccountsTests
{
    [GeneratedRegex("^SYS-[A-Z0-9-]{1,16}$")]
    private static partial Regex SystemCode();

    [Fact]
    public void Every_system_account_code_starts_with_SYS_and_has_at_most_20_safe_characters()
    {
        Assert.All(SystemAccounts.All, account => Assert.Matches(SystemCode(), account.Code));
    }

    [Fact]
    public void System_account_codes_are_unique_and_every_account_has_a_name()
    {
        Assert.Equal(SystemAccounts.All.Count, SystemAccounts.All.Select(a => a.Code).Distinct().Count());
        Assert.All(SystemAccounts.All, account => Assert.False(string.IsNullOrWhiteSpace(account.Name)));
    }

    [Fact]
    public void The_bank_clearing_account_is_listed()
    {
        Assert.Contains(SystemAccounts.BankClearing, SystemAccounts.All);
    }
}
