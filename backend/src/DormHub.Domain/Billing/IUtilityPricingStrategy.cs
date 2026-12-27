namespace DormHub.Domain.Billing;

public sealed record TierCharge(int TierOrder, decimal Units, decimal UnitPrice, decimal Amount);

public sealed record PricingResult(decimal TotalAmount, IReadOnlyList<TierCharge> Charges);

/// <summary>Strategy Pattern: how the money for a given usage is calculated.</summary>
public interface IUtilityPricingStrategy
{
    PricingResult Calculate(decimal usage, IReadOnlyCollection<TariffRate> tariffs);
}