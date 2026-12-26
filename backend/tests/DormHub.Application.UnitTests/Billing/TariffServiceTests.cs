using Xunit;
using DormHub.Application.Billing;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class TariffServiceTests
{
    private readonly FakeTariffRepository _repository = new();
    private readonly FakeAuditLogger _audit = new();
    private readonly TariffService _service;

    public TariffServiceTests()
    {
        _service = new TariffService(_repository, new TieredPricingStrategy(), new FakeUnitOfWork(), _audit);
    }

    private static CreateTariffCommand ValidElectricTariff(DateOnly? effectiveFrom = null) => new(
        "Electric", effectiveFrom ?? new DateOnly(2026, 1, 1),
        new[]
        {
            new TariffTierInput(0, 100, 2000),
            new TariffTierInput(100, 200, 2500),
            new TariffTierInput(200, null, 3000)
        });

    [Fact]
    public async Task CreateAsync_ValidTiers_StoresThemWithTierOrderStartingAtOne()
    {
        var result = await _service.CreateAsync(ValidElectricTariff());

        Assert.Equal(3, result.Tiers.Count);
        Assert.Equal(1, result.Tiers[0].TierOrder);
        Assert.Equal(3, _repository.Items.Count);
        Assert.Contains("CREATE_TARIFF", _audit.Actions);
    }

    [Fact]
    public async Task CreateAsync_SameTypeAndEffectiveDateTwice_ThrowsDuplicateTariff()
    {
        await _service.CreateAsync(ValidElectricTariff());

        var ex = await Assert.ThrowsAsync<DuplicateTariffException>(() => _service.CreateAsync(ValidElectricTariff()));

        Assert.Equal("DUPLICATE_TARIFF", ex.ErrorCode);
    }

    [Fact]
    public async Task CreateAsync_NewEffectiveDate_KeepsTheOldTariffForOldBills()
    {
        await _service.CreateAsync(ValidElectricTariff(new DateOnly(2026, 1, 1)));
        await _service.CreateAsync(new CreateTariffCommand("Electric", new DateOnly(2026, 7, 1),
            new[] { new TariffTierInput(0, 100, 2100), new TariffTierInput(100, null, 3200) }));

        var inJune = await _repository.GetEffectiveTiersAsync(UtilityType.Electric, new DateOnly(2026, 6, 1));
        var inJuly = await _repository.GetEffectiveTiersAsync(UtilityType.Electric, new DateOnly(2026, 7, 1));

        Assert.Equal(3, inJune.Count);
        Assert.Equal(2, inJuly.Count);
    }

    [Fact]
    public async Task CreateAsync_TiersWithAGap_ThrowsInvalidTariff()
    {
        var command = new CreateTariffCommand("Water", new DateOnly(2026, 1, 1),
            new[] { new TariffTierInput(0, 10, 7000), new TariffTierInput(15, null, 9000) });

        await Assert.ThrowsAsync<InvalidTariffException>(() => _service.CreateAsync(command));
    }

    [Fact]
    public async Task CreateAsync_LastTierHasAnUpperLimit_ThrowsInvalidTariff()
    {
        var command = new CreateTariffCommand("Water", new DateOnly(2026, 1, 1),
            new[] { new TariffTierInput(0, 10, 7000), new TariffTierInput(10, 20, 9000) });

        await Assert.ThrowsAsync<InvalidTariffException>(() => _service.CreateAsync(command));
    }

    [Fact]
    public async Task CreateAsync_NoTiers_ThrowsInvalidTariff()
    {
        var command = new CreateTariffCommand("Water", new DateOnly(2026, 1, 1), Array.Empty<TariffTierInput>());

        await Assert.ThrowsAsync<InvalidTariffException>(() => _service.CreateAsync(command));
    }

    [Fact]
    public async Task CreateAsync_UnknownUtilityType_ThrowsInvalidTariff()
    {
        var command = new CreateTariffCommand("Gas", new DateOnly(2026, 1, 1), new[] { new TariffTierInput(0, null, 5000) });

        await Assert.ThrowsAsync<InvalidTariffException>(() => _service.CreateAsync(command));
    }

    [Fact]
    public async Task ListAsync_FilterByType_ReturnsOnlyThatType()
    {
        await _service.CreateAsync(ValidElectricTariff());
        await _service.CreateAsync(new CreateTariffCommand("Water", new DateOnly(2026, 1, 1),
            new[] { new TariffTierInput(0, 10, 7000), new TariffTierInput(10, null, 9000) }));

        var electric = await _service.ListAsync("electric");
        var all = await _service.ListAsync(null);

        Assert.Single(electric);
        Assert.Equal(2, all.Count);
    }
}
