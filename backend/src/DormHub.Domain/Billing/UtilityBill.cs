namespace DormHub.Domain.Billing;

/// <summary>Electricity and water bill of one room for one month (aggregate root).</summary>
public class UtilityBill
{
    /// <summary>Late penalty: 2% of the unpaid principal for every month (or part of it) overdue.</summary>
    public const decimal LatePenaltyRatePerMonth = 0.02m;

    private readonly List<StudentBillShare> _shares = new();
    private readonly List<Payment> _payments = new();

    public Guid Id { get; private set; }
    public Guid RoomId { get; private set; }
    public Guid ReadingId { get; private set; }
    public BillingMonth BillingMonth { get; private set; }
    public decimal ElectricAmount { get; private set; }
    public decimal WaterAmount { get; private set; }
    public DateOnly DueDate { get; private set; }
    public BillStatus Status { get; private set; }
    public Guid IssuedByUserId { get; private set; }
    public DateTime CreatedAt { get; private set; }

    public IReadOnlyList<StudentBillShare> Shares => _shares;
    public IReadOnlyList<Payment> Payments => _payments;

    public decimal BaseAmount => ElectricAmount + WaterAmount;
    public decimal PenaltyAmount => _shares.Sum(s => s.PenaltyAmount);
    public decimal TotalAmount => BaseAmount + PenaltyAmount;
    public decimal PaidAmount => _shares.Sum(s => s.PaidAmount);
    public decimal Balance => TotalAmount - PaidAmount;

    private UtilityBill() { }   // required by the ORM

    public static UtilityBill Create(
        UtilityMeterReading reading, decimal electricAmount, decimal waterAmount,
        IReadOnlyList<ResidentStay> stays, Guid issuedByUserId, DateTime nowUtc)
    {
        ArgumentNullException.ThrowIfNull(reading);
        var allocations = BillShareAllocator.Allocate(electricAmount + waterAmount, stays);

        var bill = new UtilityBill
        {
            Id = Guid.NewGuid(),
            RoomId = reading.RoomId,
            ReadingId = reading.Id,
            BillingMonth = reading.BillingMonth,
            ElectricAmount = electricAmount,
            WaterAmount = waterAmount,
            DueDate = reading.BillingMonth.DefaultDueDate,
            Status = BillStatus.Unpaid,
            IssuedByUserId = issuedByUserId,
            CreatedAt = nowUtc
        };

        foreach (var a in allocations)
            bill._shares.Add(StudentBillShare.Create(bill.Id, a.StudentId, a.Days, a.Amount));

        return bill;
    }

    /// <summary>Marks the bill Overdue after DueDate and adds the penalty to unsettled shares.</summary>
    public void ApplyLatePenalty(DateOnly today)
    {
        if (Status == BillStatus.Paid || today <= DueDate) return;

        var daysLate = today.DayNumber - DueDate.DayNumber;
        var monthsOverdue = (int)Math.Ceiling(daysLate / 30.0);

        foreach (var share in _shares.Where(s => !s.IsSettled))
            share.ApplyPenalty(LatePenaltyRatePerMonth, monthsOverdue);

        RefreshStatus(today);
    }

    /// <summary>Records a partial or full payment of one student.</summary>
    public Payment RecordPayment(
        Guid studentId, decimal amount, PaymentMethod method, string? transactionCode,
        Guid receivedByUserId, DateTime paidAtUtc)
    {
        if (Status == BillStatus.Paid)
            throw new BillAlreadyPaidException("This bill is already fully paid and cannot be changed.");

        var share = _shares.FirstOrDefault(s => s.StudentId == studentId)
            ?? throw new StudentNotInBillException("This student has no share in the bill.");

        var today = DateOnly.FromDateTime(paidAtUtc);
        ApplyLatePenalty(today);   // a late payer also pays the penalty up to the payment date

        var payment = Payment.Create(Id, share.Id, studentId, amount, method, transactionCode, receivedByUserId, paidAtUtc);
        if (amount > share.Balance)
            throw new PaymentExceedsBalanceException($"Payment ({amount}) exceeds the remaining balance ({share.Balance}).");

        share.AddPayment(amount);
        _payments.Add(payment);
        RefreshStatus(today);
        return payment;
    }

    public bool HasOutstandingBalance(Guid studentId) =>
        _shares.Any(s => s.StudentId == studentId && !s.IsSettled);

    public void RefreshStatus(DateOnly today)
    {
        if (_shares.All(s => s.IsSettled)) Status = BillStatus.Paid;
        else if (today > DueDate) Status = BillStatus.Overdue;
        else if (PaidAmount > 0) Status = BillStatus.PartiallyPaid;
        else Status = BillStatus.Unpaid;
    }
}