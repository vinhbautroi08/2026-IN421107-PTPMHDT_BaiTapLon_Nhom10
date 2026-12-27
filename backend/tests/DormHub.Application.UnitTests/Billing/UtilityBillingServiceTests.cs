using Xunit;
using DormHub.Application.Billing;
using DormHub.Application.Shared;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class UtilityBillingServiceTests
{
    // February 2026 fixture: electric 150 kWh = 100*2000 + 50*2500 = 325,000 ; water 25 m3 = 220,000 ; total 545,000.
    // Residents: A stays 28 days, B 19 days (from 10 Feb), C 5 days (leaves on 5 Feb) => 52 days.
    private static async Task<(BillingFixture Fixture, UtilityBillDto Bill)> CreateBillAsync()
    {
        var f = new BillingFixture();
        await f.RecordFebruaryReadingAsync();
        var bill = await f.Billing.GenerateAsync(new GenerateBillCommand(f.RoomId, "2026-02"));
        return (f, bill);
    }

    [Fact]
    public async Task GenerateAsync_AppliesTieredPricingToElectricAndWater()
    {
        var (_, bill) = await CreateBillAsync();

        Assert.Equal(325_000m, bill.ElectricAmount);
        Assert.Equal(220_000m, bill.WaterAmount);
        Assert.Equal(545_000m, bill.TotalAmount);
    }

    [Fact]
    public async Task GenerateAsync_SplitsByDaysStayed_AndTheSharesAddUp()
    {
        var (_, bill) = await CreateBillAsync();

        Assert.Equal(new[] { 28, 19, 5 }, bill.Shares.Select(s => s.DaysStayed).OrderByDescending(d => d).ToArray());
        Assert.Equal(545_000m, bill.Shares.Sum(s => s.ShareAmount));
    }

    [Fact]
    public async Task GenerateAsync_RoundingLeftover_GoesToTheLargestFractions()
    {
        // 545,000 x 28/52 = 293,461.53 | x 19/52 = 199,134.61 | x 5/52 = 52,403.84  => floors add up to 544,998, so 2 dong are left over.
        var (f, bill) = await CreateBillAsync();

        Assert.Equal(293_461m, bill.Shares.First(s => s.StudentId == f.StudentA).ShareAmount);
        Assert.Equal(199_135m, bill.Shares.First(s => s.StudentId == f.StudentB).ShareAmount);
        Assert.Equal(52_404m, bill.Shares.First(s => s.StudentId == f.StudentC).ShareAmount);
    }

    [Fact]
    public async Task GenerateAsync_WritesAnAuditLogEntry()
    {
        var (f, _) = await CreateBillAsync();

        Assert.Contains("GENERATE_UTILITY_BILL", f.Audit.Actions);
    }

    [Fact]
    public async Task GenerateAsync_SecondBillForTheSamePeriod_ThrowsDuplicateBillPeriod()
    {
        var (f, _) = await CreateBillAsync();

        var ex = await Assert.ThrowsAsync<DuplicateBillPeriodException>(
            () => f.Billing.GenerateAsync(new GenerateBillCommand(f.RoomId, "2026-02")));

        Assert.Equal("DUPLICATE_BILL_PERIOD", ex.ErrorCode);
    }

    [Fact]
    public async Task GenerateAsync_NoMeterReadingForTheMonth_ThrowsNotFound()
    {
        var f = new BillingFixture();

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => f.Billing.GenerateAsync(new GenerateBillCommand(f.RoomId, "2026-05")));

        Assert.Equal("METER_READING_NOT_FOUND", ex.ErrorCode);
    }

    [Fact]
    public async Task GenerateAsync_NoOneLivedInTheRoom_ThrowsNoActiveResidents()
    {
        var f = new BillingFixture(noResidents: true);
        await f.RecordFebruaryReadingAsync();

        await Assert.ThrowsAsync<NoActiveResidentsException>(
            () => f.Billing.GenerateAsync(new GenerateBillCommand(f.RoomId, "2026-02")));
    }

    [Fact]
    public async Task GenerateAsync_NoTariffConfigured_ThrowsTariffNotConfigured()
    {
        var f = new BillingFixture(noTariff: true);
        await f.RecordFebruaryReadingAsync();

        await Assert.ThrowsAsync<TariffNotConfiguredException>(
            () => f.Billing.GenerateAsync(new GenerateBillCommand(f.RoomId, "2026-02")));
    }

    [Fact]
    public async Task RecordPaymentAsync_PartialPayment_StatusPartiallyPaidAndAuditLogged()
    {
        var (f, bill) = await CreateBillAsync();
        var share = bill.Shares[0];

        var result = await f.Billing.RecordPaymentAsync(bill.Id, new RecordPaymentCommand(share.StudentId, 10_000, "cash"));

        Assert.Equal("PartiallyPaid", result.BillStatus);
        Assert.Equal(share.ShareAmount - 10_000m, result.StudentBalance);
        Assert.Contains("CONFIRM_PAYMENT", f.Audit.Actions);
    }

    [Fact]
    public async Task RecordPaymentAsync_UnknownBill_ThrowsNotFound()
    {
        var (f, bill) = await CreateBillAsync();

        var ex = await Assert.ThrowsAsync<NotFoundException>(
            () => f.Billing.RecordPaymentAsync(Guid.NewGuid(), new RecordPaymentCommand(bill.Shares[0].StudentId, 1, "Cash")));

        Assert.Equal("BILL_NOT_FOUND", ex.ErrorCode);
    }

    [Fact]
    public async Task RecordPaymentAsync_UnknownPaymentMethod_ThrowsInvalidPayment()
    {
        var (f, bill) = await CreateBillAsync();

        await Assert.ThrowsAsync<InvalidPaymentException>(
            () => f.Billing.RecordPaymentAsync(bill.Id, new RecordPaymentCommand(bill.Shares[0].StudentId, 1, "Bitcoin")));
    }

    [Fact]
    public async Task GetReceiptPdfAsync_BillNotFullyPaid_ThrowsReceiptNotAvailable()
    {
        var (f, bill) = await CreateBillAsync();

        var ex = await Assert.ThrowsAsync<DormHub.Domain.Common.DomainException>(() => f.Billing.GetReceiptPdfAsync(bill.Id));

        Assert.Equal("RECEIPT_NOT_AVAILABLE", ex.ErrorCode);
    }

    private static async Task PayEverythingAsync(BillingFixture f, UtilityBillDto bill)
    {
        foreach (var share in bill.Shares)
            await f.Billing.RecordPaymentAsync(bill.Id, new RecordPaymentCommand(share.StudentId, share.Balance, "BankTransfer", "FT999"));
    }

    [Fact]
    public async Task RecordPaymentAsync_EveryShareSettled_BillBecomesPaid()
    {
        var (f, bill) = await CreateBillAsync();

        await PayEverythingAsync(f, bill);

        Assert.Equal("Paid", (await f.Billing.GetAsync(bill.Id)).Status);
    }

    [Fact]
    public async Task GetReceiptPdfAsync_PaidBillRequestedByStaff_ContainsEveryShare()
    {
        var (f, bill) = await CreateBillAsync();
        await PayEverythingAsync(f, bill);

        var pdf = await f.Billing.GetReceiptPdfAsync(bill.Id);

        Assert.True(pdf.Length > 0);
        Assert.Equal(3, f.Receipts.LastModel!.Lines.Count);
    }

    [Fact]
    public async Task GetReceiptPdfAsync_StudentRequestsOwnBill_SeesOnlyTheirOwnShare()
    {
        var (f, bill) = await CreateBillAsync();
        await PayEverythingAsync(f, bill);
        f.User.Role = "Student";
        f.User.StudentId = f.StudentA;

        await f.Billing.GetReceiptPdfAsync(bill.Id);

        Assert.Single(f.Receipts.LastModel!.Lines);
    }

    [Fact]
    public async Task GetAsync_StudentWithoutAShare_GetsNotFound_AntiIdor()
    {
        var (f, bill) = await CreateBillAsync();
        f.User.Role = "Student";
        f.User.StudentId = Guid.NewGuid();

        await Assert.ThrowsAsync<NotFoundException>(() => f.Billing.GetAsync(bill.Id));
        await Assert.ThrowsAsync<NotFoundException>(() => f.Billing.GetReceiptPdfAsync(bill.Id));
    }

    [Fact]
    public async Task RefreshOverdueAsync_BillPastDueDate_MarksOverdueAndAddsPenaltyOnlyOnce()
    {
        var (f, bill) = await CreateBillAsync();
        f.Time.SetUtcNow(new DateTimeOffset(2026, 3, 15, 8, 0, 0, TimeSpan.Zero));

        var changed = await f.Billing.RefreshOverdueAsync();
        var after = await f.Billing.GetAsync(bill.Id);
        await f.Billing.RefreshOverdueAsync();
        var again = await f.Billing.GetAsync(bill.Id);

        Assert.Equal(1, changed);
        Assert.Equal("Overdue", after.Status);
        Assert.True(after.PenaltyAmount > 0);
        Assert.Equal(after.PenaltyAmount, again.PenaltyAmount);
    }

    [Fact]
    public async Task StudentHasOutstandingBalanceAsync_AfterGenerate_IsTrueUntilEverythingIsPaid()
    {
        var (f, bill) = await CreateBillAsync();
        Assert.True(await f.BillRepository.StudentHasOutstandingBalanceAsync(bill.Shares[0].StudentId));

        await PayEverythingAsync(f, bill);

        Assert.False(await f.BillRepository.StudentHasOutstandingBalanceAsync(bill.Shares[0].StudentId));
    }
}
