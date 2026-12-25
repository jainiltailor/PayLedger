using System.Text.RegularExpressions;

namespace PayLedger.Api.Ledger;

// JK's part of task 2: the rule every amount a caller sends must pass.
// Amounts arrive as text in pounds, such as "10.50", and are turned into whole pence without
// ever going through a decimal or double, so "10.005" can't be rounded into something it isn't.
public static partial class MoneyRules
{
    // £1,000,000,000.00. Far above any real transfer, and far below what a long can hold,
    // so adding up any number of amounts in one transaction can't overflow.
    public static readonly Money Max = new(100_000_000_000);

    // Digits, then optionally a point and one or two digits. No sign, spaces, commas or exponents.
    [GeneratedRegex(@"^(?<pounds>\d{1,10})(\.(?<pence>\d{1,2}))?$")]
    private static partial Regex AmountPattern();

    public static bool TryParseAmount(string? text, out Money amount, out string error)
    {
        amount = Money.Zero;

        if (string.IsNullOrEmpty(text))
        {
            error = "Amount is required, in pounds, such as \"10.50\".";
            return false;
        }

        var match = AmountPattern().Match(text);
        if (!match.Success)
        {
            error = IsPartPenny(text)
                ? "Amount can't have more than two decimal places: PayLedger works in whole pence."
                : "Amount must be a positive number of pounds with at most two decimal places, such as \"10.50\".";
            return false;
        }

        var pounds = long.Parse(match.Groups["pounds"].Value);
        var pence = match.Groups["pence"].Success ? int.Parse(match.Groups["pence"].Value.PadRight(2, '0')) : 0;
        var parsed = new Money((pounds * 100) + pence);

        if (parsed <= Money.Zero)
        {
            error = "Amount must be more than zero.";
            return false;
        }

        if (parsed > Max)
        {
            error = $"Amount can't be more than {Max}.";
            return false;
        }

        amount = parsed;
        error = "";
        return true;
    }

    // "10.005": a well-written amount, except that it has more than two decimal places.
    private static bool IsPartPenny(string text)
    {
        var parts = text.Split('.');
        return parts.Length == 2
            && parts[0].Length > 0 && parts[0].All(char.IsAsciiDigit)
            && parts[1].Length > 2 && parts[1].All(char.IsAsciiDigit);
    }
}
