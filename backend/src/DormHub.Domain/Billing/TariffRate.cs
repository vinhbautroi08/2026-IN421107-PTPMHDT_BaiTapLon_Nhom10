namespace DormHub.Domain.Billing;

/// <summary>
/// One tier of the progressive tariff. Usage in (FromUnit, ToUnit] is charged at UnitPrice.
/// ToUnit = null means "no upper limit".
/// </summary>
public class TariffRate
{
    public Guid Id { get; private set; }
    public UtilityType UtilityType { get; private set; }
    public int TierOrder { get; private set; }
    public decimal FromUnit { get; private set; }
    public decimal? ToUnit { get; private set; }
    public decimal UnitPrice { get; private set; }
    public DateOnly EffectiveFrom { get; private set; }

    private TariffRate() { }   // required by the ORM

    public static TariffRate Create(
        UtilityType utilityType, int tierOrder, decimal fromUnit, decimal? toUnit,
        decimal unitPrice, DateOnly effectiveFrom)
    {
        if (tierOrder < 1)
            throw new InvalidTariffException("Tier order must start at 1.");
        if (fromUnit < 0)
            throw new InvalidTariffException("FromUnit cannot be negative.");
        if (toUnit is not null && toUnit <= fromUnit)
            throw new InvalidTariffException("ToUnit must be greater than FromUnit.");
        if (unitPrice <= 0)
            throw new InvalidTariffException("Unit price must be greater than zero.");

        return new TariffRate
        {
            Id = Guid.NewGuid(),
            UtilityType = utilityType,
            TierOrder = tierOrder,
            FromUnit = fromUnit,
            ToUnit = toUnit,
            UnitPrice = unitPrice,
            EffectiveFrom = effectiveFrom
        };
    }
}