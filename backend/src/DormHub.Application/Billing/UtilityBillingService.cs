using DormHub.Application.Shared;
using DormHub.Domain.Billing;
using DormHub.Domain.Common;

namespace DormHub.Application.Billing;

/// <summary>FR-04.2 and FR-04.3: generate bills, record payments, apply late penalties, build receipts.</summary>
public class UtilityBillingService(
    IUtilityBillRepository bills,
    IUtilityMeterReadingRepository readings,
    ITariffRateRepository tariffs,
    IResidencyLookup residency,
    IUtilityPricingStrategy pricing,
    IReceiptPdfGenerator receiptGenerator,
    IUnitOfWork unitOfWork,
    IAuditLogger auditLogger,
    ICurrentUser currentUser,
    TimeProvider timeProvider)
{
    public async Task<UtilityBillDto> GenerateAsync(GenerateBillCommand command, CancellationToken ct = default)
    {
        var month = BillingMonth.Parse(command.BillingMonth);

        if (await residency.GetRoomNumberAsync(command.RoomId, ct) is null)
            throw new NotFoundException("ROOM_NOT_FOUND", "Room not found.");

        // BR-05: one bill per room per billing month.
        if (await bills.ExistsAsync(command.RoomId, month, ct))
            throw new DuplicateBillPeriodException($"A bill for room {command.RoomId} in {month} already exists.");

        var reading = await readings.GetAsync(command.RoomId, month, ct)
            ?? throw new NotFoundException("METER_READING_NOT_FOUND", $"Record the meter reading of {month} before generating the bill.");

        // Tariffs that were in force at the start of the billing month, so old bills are never recalculated.
        var electricTiers = await tariffs.GetEffectiveTiersAsync(UtilityType.Electric, month.FirstDay, ct);
        var waterTiers = await tariffs.GetEffectiveTiersAsync(UtilityType.Water, month.FirstDay, ct);

        var electric = pricing.Calculate(reading.ElectricUsage, electricTiers.ToList());
        var water = pricing.Calculate(reading.WaterUsage, waterTiers.ToList());

        var residents = await residency.GetResidentsAsync(command.RoomId, month, ct);
        var stays = residents
            .Select(r => new ResidentStay(r.StudentId, month.OverlapDays(r.StartDate, r.EndDate)))
            .ToList();

        var now = timeProvider.GetUtcNow().UtcDateTime;
        var bill = UtilityBill.Create(reading, electric.TotalAmount, water.TotalAmount, stays, currentUser.UserId, now);

        await bills.AddAsync(bill, ct);
        await unitOfWork.SaveChangesAsync(ct);
        await auditLogger.LogAsync("GENERATE_UTILITY_BILL", nameof(UtilityBill), bill.Id.ToString(),
            new { bill.RoomId, Month = month.ToString(), bill.TotalAmount }, ct);

        return bill.ToDto();
    }

    public async Task<PaymentResult> RecordPaymentAsync(Guid billId, RecordPaymentCommand command, CancellationToken ct = default)
    {
        var bill = await bills.GetByIdAsync(billId, ct)
            ?? throw new NotFoundException("BILL_NOT_FOUND", "Utility bill not found.");

        if (!Enum.TryParse<PaymentMethod>(command.Method, ignoreCase: true, out var method))
            throw new InvalidPaymentException("Payment method must be Cash or BankTransfer.");

        var payment = bill.RecordPayment(
            command.StudentId, command.Amount, method, command.TransactionCode,
            currentUser.UserId, timeProvider.GetUtcNow().UtcDateTime);

        await unitOfWork.SaveChangesAsync(ct);
        await auditLogger.LogAsync("CONFIRM_PAYMENT", nameof(Payment), payment.Id.ToString(),
            new { BillId = bill.Id, payment.StudentId, payment.Amount, payment.ReceiptNo }, ct);

        var balance = bill.Shares.First(s => s.StudentId == command.StudentId).Balance;
        return new PaymentResult(payment.Id, payment.ReceiptNo, bill.Status.ToString(), balance);
    }

    public async Task<UtilityBillDto> GetAsync(Guid billId, CancellationToken ct = default)
    {
        var bill = await LoadVisibleBillAsync(billId, ct);
        bill.ApplyLatePenalty(Today());     // lazy overdue check (status and penalty are always current)
        return bill.ToDto();
    }

    /// <summary>FR-04.3: PDF receipt, available once the bill is 100% paid.</summary>
    public async Task<byte[]> GetReceiptPdfAsync(Guid billId, CancellationToken ct = default)
    {
        var bill = await LoadVisibleBillAsync(billId, ct);
        if (bill.Status != BillStatus.Paid)
            throw new DomainException("RECEIPT_NOT_AVAILABLE", "The receipt is available only after the bill is fully paid.", ErrorKind.Conflict);

        var roomNumber = await residency.GetRoomNumberAsync(bill.RoomId, ct) ?? "N/A";
        var shares = IsStudent
            ? bill.Shares.Where(s => s.StudentId == currentUser.StudentId).ToList()   // IDOR: a student sees only their own share
            : bill.Shares.ToList();

        var names = await residency.GetStudentNamesAsync(shares.Select(s => s.StudentId), ct);
        var lines = shares
            .Select(s => new ReceiptLine(
                names.TryGetValue(s.StudentId, out var n) ? n : s.StudentId.ToString(),
                s.DaysStayed, s.ShareAmount, s.PenaltyAmount, s.PaidAmount))
            .ToList();

        var shareIds = shares.Select(s => s.Id).ToHashSet();
        var receiptNumbers = bill.Payments.Where(p => shareIds.Contains(p.StudentBillShareId)).Select(p => p.ReceiptNo).ToList();

        var model = new ReceiptModel(
            bill.Id, roomNumber, bill.BillingMonth.ToString(), bill.DueDate,
            bill.ElectricAmount, bill.WaterAmount, bill.PenaltyAmount, bill.TotalAmount,
            lines, receiptNumbers, timeProvider.GetUtcNow().UtcDateTime);

        return receiptGenerator.Generate(model);
    }

    /// <summary>Daily job (or a manual call): marks bills Overdue and adds late penalties. Returns the number of bills changed.</summary>
    public async Task<int> RefreshOverdueAsync(CancellationToken ct = default)
    {
        var today = Today();
        var overdue = await bills.ListUnsettledPastDueAsync(today, ct);
        foreach (var bill in overdue) bill.ApplyLatePenalty(today);

        if (overdue.Count > 0) await unitOfWork.SaveChangesAsync(ct);
        return overdue.Count;
    }

    private bool IsStudent => string.Equals(currentUser.Role, "Student", StringComparison.OrdinalIgnoreCase);

    private DateOnly Today() => DateOnly.FromDateTime(timeProvider.GetUtcNow().UtcDateTime);

    /// <summary>NFR-01 (anti-IDOR): a student may only see a bill in which they have a share.</summary>
    private async Task<UtilityBill> LoadVisibleBillAsync(Guid billId, CancellationToken ct)
    {
        var bill = await bills.GetByIdAsync(billId, ct)
            ?? throw new NotFoundException("BILL_NOT_FOUND", "Utility bill not found.");

        if (IsStudent && bill.Shares.All(s => s.StudentId != currentUser.StudentId))
            throw new NotFoundException("BILL_NOT_FOUND", "Utility bill not found.");   // 404 instead of 403: do not reveal it exists

        return bill;
    }
}
