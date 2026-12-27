using System.Globalization;

namespace DormHub.Domain.Billing;

/// <summary>Value object for a billing period, written "YYYY-MM" in the API and database.</summary>
public readonly record struct BillingMonth : IComparable<BillingMonth>
{
    public int Year { get; }
    public int Month { get; }

    public BillingMonth(int year, int month)
    {
        if (year < 2000 || year > 2100)
            throw new InvalidBillingMonthException("Billing year must be between 2000 and 2100.");
        if (month < 1 || month > 12)
            throw new InvalidBillingMonthException("Billing month must be between 1 and 12.");
        Year = year;
        Month = month;
    }

    /// <summary>Parses exactly "yyyy-MM", for example "2026-03".</summary>
    public static BillingMonth Parse(string? value)
    {
        if (value is null
            || !DateTime.TryParseExact(value, "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
        {
            throw new InvalidBillingMonthException("Billing month must use the format yyyy-MM (for example 2026-03).");
        }
        return new BillingMonth(d.Year, d.Month);
    }

    public DateOnly FirstDay => new(Year, Month, 1);
    public int DaysInMonth => DateTime.DaysInMonth(Year, Month);
    public DateOnly LastDay => new(Year, Month, DaysInMonth);

    public BillingMonth Next() => Month == 12 ? new BillingMonth(Year + 1, 1) : new BillingMonth(Year, Month + 1);

    /// <summary>Default payment deadline: the 10th day of the following month.</summary>
    public DateOnly DefaultDueDate
    {
        get
        {
            var next = Next();
            return new DateOnly(next.Year, next.Month, 10);
        }
    }

    /// <summary>Number of days (inclusive) that the period [start, end] overlaps this month.</summary>
    public int OverlapDays(DateOnly start, DateOnly end)
    {
        var from = start > FirstDay ? start : FirstDay;
        var to = end < LastDay ? end : LastDay;
        return to < from ? 0 : to.DayNumber - from.DayNumber + 1;
    }

    public int CompareTo(BillingMonth other) =>
        Year != other.Year ? Year.CompareTo(other.Year) : Month.CompareTo(other.Month);

    public static bool operator <(BillingMonth a, BillingMonth b) => a.CompareTo(b) < 0;
    public static bool operator >(BillingMonth a, BillingMonth b) => a.CompareTo(b) > 0;
    public static bool operator <=(BillingMonth a, BillingMonth b) => a.CompareTo(b) <= 0;
    public static bool operator >=(BillingMonth a, BillingMonth b) => a.CompareTo(b) >= 0;

    public override string ToString() => $"{Year:D4}-{Month:D2}";
}