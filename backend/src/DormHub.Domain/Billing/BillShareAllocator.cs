namespace DormHub.Domain.Billing;

public sealed record ResidentStay(Guid StudentId, int Days);

public sealed record ShareAllocation(Guid StudentId, int Days, decimal Amount);

/// <summary>
/// Splits a whole-VND amount in proportion to the days each student stayed.
/// Uses the "largest remainder" method so the shares always add up to the total.
/// </summary>
public static class BillShareAllocator
{
    public static IReadOnlyList<ShareAllocation> Allocate(decimal totalAmount, IReadOnlyList<ResidentStay> stays)
    {
        if (totalAmount < 0 || decimal.Truncate(totalAmount) != totalAmount)
            throw new ArgumentException("Total amount must be a non-negative whole number of VND.", nameof(totalAmount));

        // One student may appear twice in a month (room transfer): merge their days.
        var merged = stays
            .Where(s => s.Days > 0)
            .GroupBy(s => s.StudentId)
            .Select(g => new ResidentStay(g.Key, g.Sum(s => s.Days)))
            .ToList();

        if (merged.Count == 0)
            throw new NoActiveResidentsException("No student has an effective contract in this room during the billing month.");

        var totalDays = merged.Sum(s => s.Days);

        var rows = merged
            .Select((stay, index) =>
            {
                var exact = totalAmount * stay.Days / totalDays;
                var floor = Math.Floor(exact);
                return (Stay: stay, Index: index, Floor: floor, Fraction: exact - floor);
            })
            .ToList();

        var remainder = (int)(totalAmount - rows.Sum(r => r.Floor));
        var bonusIndexes = rows
            .OrderByDescending(r => r.Fraction)
            .ThenBy(r => r.Index)
            .Take(remainder)
            .Select(r => r.Index)
            .ToHashSet();

        return rows
            .Select(r => new ShareAllocation(
                r.Stay.StudentId, r.Stay.Days, r.Floor + (bonusIndexes.Contains(r.Index) ? 1 : 0)))
            .ToList();
    }
}