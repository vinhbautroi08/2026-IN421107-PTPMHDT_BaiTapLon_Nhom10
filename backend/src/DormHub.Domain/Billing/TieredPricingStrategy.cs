namespace DormHub.Domain.Billing;

/// <summary>Progressive pricing: every tier only charges the units that fall inside it.</summary>
public sealed class TieredPricingStrategy : IUtilityPricingStrategy
{
    public PricingResult Calculate(decimal usage, IReadOnlyCollection<TariffRate> tariffs)
    {
        if (usage < 0)
            throw new InvalidMeterReadingException("Usage cannot be negative.");
        if (tariffs.Count == 0)
            throw new TariffNotConfiguredException("No tariff tiers are configured for this utility.");

        var tiers = tariffs.OrderBy(t => t.TierOrder).ToList();
        EnsureTiersAreContinuous(tiers);

        var last = tiers[^1];
        if (last.ToUnit is not null && usage > last.ToUnit.Value)
            throw new TariffNotConfiguredException(
                $"Usage {usage} exceeds the highest configured tier ({last.ToUnit}).");

        var charges = new List<TierCharge>();
        foreach (var tier in tiers)
        {
            if (usage <= tier.FromUnit) break;

            var upper = tier.ToUnit is null ? usage : Math.Min(usage, tier.ToUnit.Value);
            var units = upper - tier.FromUnit;
            var amount = Math.Round(units * tier.UnitPrice, 0, MidpointRounding.AwayFromZero);
            charges.Add(new TierCharge(tier.TierOrder, units, tier.UnitPrice, amount));
        }

        return new PricingResult(charges.Sum(c => c.Amount), charges);
    }

    private static void EnsureTiersAreContinuous(IReadOnlyList<TariffRate> tiers)
    {
        if (tiers.Select(t => t.UtilityType).Distinct().Count() > 1)
            throw new InvalidTariffException("All tiers of one calculation must belong to the same utility type.");
        if (tiers[0].FromUnit != 0)
            throw new InvalidTariffException("The first tier must start at 0.");

        for (var i = 1; i < tiers.Count; i++)
        {
            if (tiers[i - 1].ToUnit is null)
                throw new InvalidTariffException("Only the last tier can have no upper limit.");
            if (tiers[i].FromUnit != tiers[i - 1].ToUnit)
                throw new InvalidTariffException("Tiers must be continuous: each tier starts where the previous one ends.");
        }
    }
}