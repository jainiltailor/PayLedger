using PayLedger.Api.Accounts;

namespace PayLedger.Tests.Accounts;

public class AccountRulesTests
{
    [Theory]
    [InlineData("ACC-1")]
    [InlineData("abc")]
    [InlineData("12345678901234567890")]
    [InlineData("  wallet-42  ")]
    public void Valid_codes_and_names_have_no_errors(string code)
    {
        Assert.Empty(AccountRules.Validate(new OpenAccountRequest(code, "Jane Smith")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("AB")]
    [InlineData("123456789012345678901")]
    [InlineData("-ACC")]
    [InlineData("ACC 1")]
    [InlineData("ACC_1")]
    [InlineData("SYS-CLEARING")]
    [InlineData("sys-mine")]
    public void Invalid_codes_are_rejected(string? code)
    {
        Assert.True(AccountRules.Validate(new OpenAccountRequest(code, "Jane Smith")).ContainsKey("code"));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void A_name_is_required(string? name)
    {
        Assert.True(AccountRules.Validate(new OpenAccountRequest("ACC-1", name)).ContainsKey("name"));
    }

    [Fact]
    public void A_name_over_100_characters_is_rejected()
    {
        Assert.True(AccountRules.Validate(new OpenAccountRequest("ACC-1", new string('a', 101))).ContainsKey("name"));
    }

    [Fact]
    public void Codes_are_stored_in_upper_case()
    {
        Assert.Equal("WALLET-42", AccountRules.NormaliseCode("  wallet-42 "));
    }
}
