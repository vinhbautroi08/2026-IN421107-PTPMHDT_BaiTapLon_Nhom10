using Xunit;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class TieredPricingStrategyTests
{
    private static readonly DateOnly From = new(2026, 1, 1);

    private static List<TariffRate> ElectricTiers() => new()
    {
        TariffRate.Create(UtilityType.Electric, 1, 0, 100, 2000, From),
        TariffRate.Create(UtilityType.Electric, 2, 100, 200, 2500, From),
        TariffRate.Create(UtilityType.Electric, 3, 200, null, 3000, From)
    };

    private static List<TariffRate> WaterTiers() => new()
    {
        TariffRate.Create(UtilityType.Water, 1, 0, 10, 7000, From),
        TariffRate.Create(UtilityType.Water, 2, 10, 20, 9000, From),
        TariffRate.Create(UtilityType.Water, 3, 20, null, 12000, From)
    };

    private readonly TieredPricingStrategy _strategy = new();

    [Theory]
    [InlineData(0, 0)]
    [InlineData(50, 100_000)]
    [InlineData(100, 200_000)]
    [InlineData(101, 202_500)]
    [InlineData(200, 450_000)]
    [InlineData(250, 600_000)]
    public void Calculate_ElectricUsage_ChargesEachTierSeparately(int usage, int expectedAmount)
    {
        var result = _strategy.Calculate(usage, ElectricTiers());

        Assert.Equal(expectedAmount, result.TotalAmount);
    }

    [Fact]
    public void Calculate_Water25CubicMeters_Returns220000()
    {
        var result = _strategy.Calculate(25, WaterTiers());

        Assert.Equal(220_000m, result.TotalAmount);
    }

    [Fact]
    public void Calculate_Usage250_ReturnsOneChargeLinePerUsedTier()
    {
        var result = _strategy.Calculate(250, ElectricTiers());

        Assert.Equal(3, result.Charges.Count);
        Assert.Equal(50m, result.Charges[2].Units);
    }

    [Fact]
    public void Calculate_TiersGivenOutOfOrder_StillCorrect()
    {
        var shuffled = ElectricTiers();
        shuffled.Reverse();

        var result = _strategy.Calculate(250, shuffled);

        Assert.Equal(600_000m, result.TotalAmount);
    }

    [Fact]
    public void Calculate_NegativeUsage_ThrowsInvalidMeterReading()
    {
        var ex = Assert.Throws<InvalidMeterReadingException>(() => _strategy.Calculate(-1, ElectricTiers()));

        Assert.Equal("INVALID_METER_READING", ex.ErrorCode);
    }

    [Fact]
    public void Calculate_NoTiersConfigured_ThrowsTariffNotConfigured()
    {
        var ex = Assert.Throws<TariffNotConfiguredException>(() => _strategy.Calculate(10, new List<TariffRate>()));

        Assert.Equal("TARIFF_NOT_CONFIGURED", ex.ErrorCode);
    }

    [Fact]
    public void Calculate_UsageAboveLastBoundedTier_ThrowsTariffNotConfigured()
    {
        var onlyOneTier = new List<TariffRate> { TariffRate.Create(UtilityType.Electric, 1, 0, 100, 2000, From) };

        Assert.Throws<TariffNotConfiguredException>(() => _strategy.Calculate(500, onlyOneTier));
    }

    [Fact]
    public void Calculate_TiersWithGap_ThrowsInvalidTariff()
    {
        var withGap = new List<TariffRate>
        {
            TariffRate.Create(UtilityType.Electric, 1, 0, 100, 2000, From),
            TariffRate.Create(UtilityType.Electric, 2, 150, null, 3000, From)
        };

        Assert.Throws<InvalidTariffException>(() => _strategy.Calculate(50, withGap));
    }

    [Fact]
    public void TariffRateCreate_ToUnitNotGreaterThanFromUnit_ThrowsInvalidTariff()
    {
        Assert.Throws<InvalidTariffException>(() => TariffRate.Create(UtilityType.Electric, 1, 100, 100, 2000, From));
    }

    [Fact]
    public void TariffRateCreate_PriceIsZero_ThrowsInvalidTariff()
    {
        Assert.Throws<InvalidTariffException>(() => TariffRate.Create(UtilityType.Electric, 1, 0, 100, 0, From));
    }
}