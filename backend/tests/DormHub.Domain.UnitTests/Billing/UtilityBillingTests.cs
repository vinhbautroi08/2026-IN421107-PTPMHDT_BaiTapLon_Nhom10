using Xunit;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class UtilityBillingTests
{
    private static readonly Guid RoomId = Guid.NewGuid();
    private static readonly Guid UserId = Guid.NewGuid();
    private static readonly Guid S1 = Guid.NewGuid();
    private static readonly Guid S2 = Guid.NewGuid();
    private static readonly Guid S3 = Guid.NewGuid();
    private static readonly DateTime Created = new(2026, 3, 1, 8, 0, 0, DateTimeKind.Utc);

    // 600,000 split 30:30:15 days => 240,000 | 240,000 | 120,000. Due 10 March.
    private static UtilityBill NewBill()
    {
        var reading = UtilityMeterReading.Create(RoomId, BillingMonth.Parse("2026-02"), 100, 250, 10, 35, UserId, Created);
        var stays = new[] { new ResidentStay(S1, 30), new ResidentStay(S2, 30), new ResidentStay(S3, 15) };
        return UtilityBill.Create(reading, 400_000, 200_000, stays, UserId, Created);
    }

    private static DateTime Utc(int month, int day) => new(2026, month, day, 9, 0, 0, DateTimeKind.Utc);

    [Fact]
    public void Create_SplitsTheTotalIntoShares()
    {
        var bill = NewBill();

        Assert.Equal(600_000m, bill.TotalAmount);
        Assert.Equal(3, bill.Shares.Count);
        Assert.Equal(600_000m, bill.Shares.Sum(s => s.ShareAmount));
    }

    [Fact]
    public void Create_DefaultsToDueOnMarch10AndStatusUnpaid()
    {
        var bill = NewBill();

        Assert.Equal(new DateOnly(2026, 3, 10), bill.DueDate);
        Assert.Equal(BillStatus.Unpaid, bill.Status);
    }

    [Fact]
    public void ApplyLatePenalty_OnTheDueDate_AddsNoPenalty()
    {
        var bill = NewBill();

        bill.ApplyLatePenalty(new DateOnly(2026, 3, 10));

        Assert.Equal(0m, bill.PenaltyAmount);
        Assert.Equal(BillStatus.Unpaid, bill.Status);
    }

    [Fact]
    public void ApplyLatePenalty_OneDayLate_Adds2PercentAndMarksOverdue()
    {
        var bill = NewBill();

        bill.ApplyLatePenalty(new DateOnly(2026, 3, 11));

        Assert.Equal(12_000m, bill.PenaltyAmount);
        Assert.Equal(BillStatus.Overdue, bill.Status);
    }

    [Fact]
    public void ApplyLatePenalty_CalledTwiceOnTheSameDay_DoesNotDoubleThePenalty()
    {
        var bill = NewBill();

        bill.ApplyLatePenalty(new DateOnly(2026, 3, 11));
        bill.ApplyLatePenalty(new DateOnly(2026, 3, 11));

        Assert.Equal(12_000m, bill.PenaltyAmount);
    }

    [Fact]
    public void ApplyLatePenalty_41DaysLate_ChargesTwoMonths()
    {
        var bill = NewBill();

        bill.ApplyLatePenalty(new DateOnly(2026, 4, 20));

        Assert.Equal(24_000m, bill.PenaltyAmount);
        Assert.Equal(624_000m, bill.TotalAmount);
    }

    [Fact]
    public void ApplyLatePenalty_PartiallyPaidShare_PenaltyUsesOnlyTheUnpaidPrincipal()
    {
        var bill = NewBill();
        bill.RecordPayment(S1, 100_000, PaymentMethod.Cash, null, UserId, Utc(3, 5));

        bill.ApplyLatePenalty(new DateOnly(2026, 3, 20));

        var share = bill.Shares.First(s => s.StudentId == S1);
        Assert.Equal(2_800m, share.PenaltyAmount);
    }

    [Fact]
    public void RecordPayment_PartialAmountBeforeDueDate_StatusBecomesPartiallyPaid()
    {
        var bill = NewBill();

        bill.RecordPayment(S1, 100_000, PaymentMethod.Cash, null, UserId, Utc(3, 5));

        Assert.Equal(BillStatus.PartiallyPaid, bill.Status);
        Assert.Equal(100_000m, bill.PaidAmount);
        Assert.True(bill.HasOutstandingBalance(S1));
    }

    [Fact]
    public void RecordPayment_EveryShareSettled_StatusBecomesPaidAndGetsReceiptNumbers()
    {
        var bill = NewBill();

        foreach (var share in bill.Shares)
            bill.RecordPayment(share.StudentId, share.Balance, PaymentMethod.BankTransfer, "FT123", UserId, Utc(3, 8));

        Assert.Equal(BillStatus.Paid, bill.Status);
        Assert.Equal(0m, bill.Balance);
        Assert.False(bill.HasOutstandingBalance(S1));
        Assert.True(bill.Payments.All(p => p.ReceiptNo.StartsWith("RCP-20260308-")));
    }

    [Fact]
    public void RecordPayment_AmountAboveTheBalance_ThrowsPaymentExceedsBalance()
    {
        var bill = NewBill();

        var ex = Assert.Throws<PaymentExceedsBalanceException>(
            () => bill.RecordPayment(S1, 999_999, PaymentMethod.Cash, null, UserId, Utc(3, 5)));

        Assert.Equal("PAYMENT_EXCEEDS_BALANCE", ex.ErrorCode);
    }

    [Fact]
    public void RecordPayment_AmountIsZero_ThrowsInvalidPayment()
    {
        var bill = NewBill();

        Assert.Throws<InvalidPaymentException>(() => bill.RecordPayment(S1, 0, PaymentMethod.Cash, null, UserId, Utc(3, 5)));
    }

    [Fact]
    public void RecordPayment_BankTransferWithoutTransactionCode_ThrowsInvalidPayment()
    {
        var bill = NewBill();

        Assert.Throws<InvalidPaymentException>(
            () => bill.RecordPayment(S1, 1000, PaymentMethod.BankTransfer, null, UserId, Utc(3, 5)));
    }

    [Fact]
    public void RecordPayment_StudentWithoutShare_ThrowsStudentNotInBill()
    {
        var bill = NewBill();

        Assert.Throws<StudentNotInBillException>(
            () => bill.RecordPayment(Guid.NewGuid(), 1000, PaymentMethod.Cash, null, UserId, Utc(3, 5)));
    }

    [Fact]
    public void RecordPayment_BillAlreadyPaid_ThrowsBillAlreadyPaid()
    {
        var bill = NewBill();
        foreach (var share in bill.Shares)
            bill.RecordPayment(share.StudentId, share.Balance, PaymentMethod.Cash, null, UserId, Utc(3, 8));

        var ex = Assert.Throws<BillAlreadyPaidException>(
            () => bill.RecordPayment(S1, 1000, PaymentMethod.Cash, null, UserId, Utc(3, 9)));

        Assert.Equal("BILL_ALREADY_PAID", ex.ErrorCode);
    }

    [Fact]
    public void RecordPayment_LatePayer_MustAlsoPayThePenalty()
    {
        var bill = NewBill();
        var share = bill.Shares.First(s => s.StudentId == S1);
        var paymentDate = Utc(3, 20);

        bill.RecordPayment(S1, 240_000, PaymentMethod.Cash, null, UserId, paymentDate);

        Assert.Equal(4_800m, share.PenaltyAmount);
        Assert.Equal(4_800m, share.Balance);
        Assert.False(share.IsSettled);

        bill.RecordPayment(S1, 4_800, PaymentMethod.Cash, null, UserId, paymentDate);

        Assert.True(share.IsSettled);
    }

    [Fact]
    public void ApplyLatePenalty_BillAlreadyPaid_ChangesNothing()
    {
        var bill = NewBill();
        foreach (var share in bill.Shares)
            bill.RecordPayment(share.StudentId, share.Balance, PaymentMethod.Cash, null, UserId, Utc(3, 8));

        bill.ApplyLatePenalty(new DateOnly(2026, 6, 1));

        Assert.Equal(0m, bill.PenaltyAmount);
        Assert.Equal(BillStatus.Paid, bill.Status);
    }
}