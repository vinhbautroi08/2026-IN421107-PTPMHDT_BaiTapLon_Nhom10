namespace DormHub.Domain.Billing;

/// <summary>The part of a room bill that one student has to pay.</summary>
public class StudentBillShare
{
    public Guid Id { get; private set; }
    public Guid UtilityBillId { get; private set; }
    public Guid StudentId { get; private set; }
    public int DaysStayed { get; private set; }
    public decimal ShareAmount { get; private set; }
    public decimal PenaltyAmount { get; private set; }
    public decimal PaidAmount { get; private set; }

    public decimal AmountDue => ShareAmount + PenaltyAmount;
    public decimal Balance => AmountDue - PaidAmount;
    public bool IsSettled => Balance <= 0;

    private StudentBillShare() { }   // required by the ORM

    internal static StudentBillShare Create(Guid billId, Guid studentId, int daysStayed, decimal shareAmount) =>
        new()
        {
            Id = Guid.NewGuid(),
            UtilityBillId = billId,
            StudentId = studentId,
            DaysStayed = daysStayed,
            ShareAmount = shareAmount
        };

    /// <summary>Penalty = rate x months overdue x unpaid principal. It never decreases.</summary>
    internal void ApplyPenalty(decimal ratePerMonth, int monthsOverdue)
    {
        var outstandingPrincipal = Math.Max(0, ShareAmount - PaidAmount);
        var computed = Math.Round(outstandingPrincipal * ratePerMonth * monthsOverdue, 0, MidpointRounding.AwayFromZero);
        PenaltyAmount = Math.Max(PenaltyAmount, computed);
    }

    internal void AddPayment(decimal amount) => PaidAmount += amount;
}