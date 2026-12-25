using System.Text.RegularExpressions;

namespace PayLedger.Api.Accounts;

// Checks a request to open a customer account before anything touches the database.
public static partial class AccountRules
{
    public const int MaxNameLength = 100;

    [GeneratedRegex("^[A-Z0-9][A-Z0-9-]{2,19}$")]
    private static partial Regex CodePattern();

    // Codes are case-insensitive for the caller and stored in upper case, so "acc-1" and "ACC-1" are the same account.
    public static string NormaliseCode(string? code) => (code ?? "").Trim().ToUpperInvariant();

    public static Dictionary<string, string[]> Validate(OpenAccountRequest request)
    {
        var errors = new Dictionary<string, string[]>();
        var code = NormaliseCode(request.Code);
        var name = (request.Name ?? "").Trim();

        if (code.Length == 0)
        {
            errors["code"] = ["Code is required."];
        }
        else if (!CodePattern().IsMatch(code))
        {
            errors["code"] = ["Code must be 3 to 20 letters, digits or hyphens, starting with a letter or digit."];
        }
        else if (code.StartsWith("SYS-", StringComparison.Ordinal))
        {
            errors["code"] = ["Codes starting with SYS- are kept for PayLedger's own system accounts."];
        }

        if (name.Length == 0)
        {
            errors["name"] = ["Name is required."];
        }
        else if (name.Length > MaxNameLength)
        {
            errors["name"] = [$"Name must be at most {MaxNameLength} characters."];
        }

        return errors;
    }
}
