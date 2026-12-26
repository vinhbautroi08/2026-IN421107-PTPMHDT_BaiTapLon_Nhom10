using DormHub.Application.Billing;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

/// <summary>Adds UtilityBillingService (bills, payments, receipts) on top of the meter reading fixture.</summary>
public sealed class BillingFixture : MeterReadingFixture
{
    public FakeBillRepository BillRepository { get; } = new();
    public FakeReceiptGenerator Receipts { get; } = new();

    public UtilityBillingService Billing { get; }

    public BillingFixture(bool noResidents = false, bool noTariff = false) : base(noResidents)
    {
        var tariffs = noTariff ? new FakeTariffRepository() : FakeTariffRepository.WithDefaultTariff();
        Billing = new UtilityBillingService(
            BillRepository, ReadingRepository, tariffs, Residency,
            new TieredPricingStrategy(), Receipts, UnitOfWork, Audit, User, Time);
    }
}
