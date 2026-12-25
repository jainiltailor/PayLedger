using System.Globalization;

namespace PayLedger.Api.Ledger;

// An amount of money in whole pence. A long holds every amount PayLedger accepts exactly, with no
// rounding: 0.1 + 0.2 is 30 pence here, where a double would give 0.30000000000000004 pounds.
public readonly record struct Money(long Pence) : IComparable<Money>
{
    public static Money Zero => new(0);

    public static Money operator +(Money a, Money b) => new(checked(a.Pence + b.Pence));

    public static Money operator -(Money a, Money b) => new(checked(a.Pence - b.Pence));

    public static Money operator -(Money a) => new(checked(-a.Pence));

    public static bool operator <(Money a, Money b) => a.Pence < b.Pence;

    public static bool operator >(Money a, Money b) => a.Pence > b.Pence;

    public static bool operator <=(Money a, Money b) => a.Pence <= b.Pence;

    public static bool operator >=(Money a, Money b) => a.Pence >= b.Pence;

    public int CompareTo(Money other) => Pence.CompareTo(other.Pence);

    // Pounds with exactly two decimal places, such as "10.50" or "-0.05", built from integers only.
    public override string ToString()
    {
        var sign = Pence < 0 ? "-" : "";
        var abs = Math.Abs(Pence);
        return string.Create(CultureInfo.InvariantCulture, $"{sign}{abs / 100}.{abs % 100:D2}");
    }
}
