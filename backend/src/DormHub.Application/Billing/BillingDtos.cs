using MediatR;
using DormHub.Domain.Billing;

namespace DormHub.Application.Billing;

public sealed record RecordMeterReadingCommand(
    Guid RoomId, string BillingMonth, int ElectricNewIndex, int WaterNewIndex,
    int? ElectricOldIndex = null, int? WaterOldIndex = null) : IRequest<MeterReadingResult>;

public sealed record MeterReadingResult(
    Guid Id, Guid RoomId, string BillingMonth,
    int ElectricOldIndex, int ElectricNewIndex, int ElectricUsage,
    int WaterOldIndex, int WaterNewIndex, int WaterUsage);

public sealed record GenerateBillCommand(Guid RoomId, string BillingMonth) : IRequest<UtilityBillDto>;

public sealed record RecordPaymentCommand(Guid StudentId, decimal Amount, string Method, string? TransactionCode = null) : IRequest<PaymentResult>
{
    public Guid BillId { get; init; }
}

public sealed record BillShareDto(
    Guid StudentId, int DaysStayed, decimal ShareAmount, decimal PenaltyAmount, decimal PaidAmount, decimal Balance);

public sealed record UtilityBillDto(
    Guid Id, Guid RoomId, string BillingMonth,
    decimal ElectricAmount, decimal WaterAmount, decimal PenaltyAmount, decimal TotalAmount, decimal PaidAmount,
    DateOnly DueDate, string Status, IReadOnlyList<BillShareDto> Shares);

public sealed record PaymentResult(Guid PaymentId, string ReceiptNo, string BillStatus, decimal StudentBalance);

internal static class BillingMapper
{
    public static MeterReadingResult ToResult(this UtilityMeterReading r) =>
        new(r.Id, r.RoomId, r.BillingMonth.ToString(),
            r.ElectricOld, r.ElectricNew, r.ElectricUsage,
            r.WaterOld, r.WaterNew, r.WaterUsage);

    public static UtilityBillDto ToDto(this UtilityBill b) =>
        new(b.Id, b.RoomId, b.BillingMonth.ToString(),
            b.ElectricAmount, b.WaterAmount, b.PenaltyAmount, b.TotalAmount, b.PaidAmount,
            b.DueDate, b.Status.ToString(),
            b.Shares.Select(s => new BillShareDto(s.StudentId, s.DaysStayed, s.ShareAmount, s.PenaltyAmount, s.PaidAmount, s.Balance)).ToList());
}
