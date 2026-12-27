using DormHub.Domain.Billing;
using Microsoft.EntityFrameworkCore;

namespace DormHub.Infrastructure.Persistence;

/// <summary>Sample tariff for the seed data (the numbers are illustrative; the group may choose real ones).</summary>
public static class TariffSeeder
{
    public static async Task SeedAsync(DormHubDbContext db, CancellationToken ct = default)
    {
        if (await db.TariffRates.AnyAsync(ct)) return;   // run safely on every start-up

        var from = new DateOnly(2026, 1, 1);
        db.TariffRates.AddRange(
            TariffRate.Create(UtilityType.Electric, 1, 0, 100, 2000, from),
            TariffRate.Create(UtilityType.Electric, 2, 100, 200, 2500, from),
            TariffRate.Create(UtilityType.Electric, 3, 200, null, 3000, from),
            TariffRate.Create(UtilityType.Water, 1, 0, 10, 7000, from),
            TariffRate.Create(UtilityType.Water, 2, 10, 20, 9000, from),
            TariffRate.Create(UtilityType.Water, 3, 20, null, 12000, from));
        await db.SaveChangesAsync(ct);
    }
}
