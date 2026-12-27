using System.ComponentModel.DataAnnotations;
using DormHub.Application.Billing;

namespace DormHub.Api.Contracts;

public sealed class RecordMeterReadingRequest
{
    public Guid RoomId { get; init; }

    /// <example>2026-02</example>
    [Required, RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "BillingMonth must use the format yyyy-MM.")]
    public string BillingMonth { get; init; } = string.Empty;

    /// <example>250</example>
    [Range(0, int.MaxValue)] public int ElectricNewIndex { get; init; }

    /// <example>25</example>
    [Range(0, int.MaxValue)] public int WaterNewIndex { get; init; }

    /// <summary>Only needed for the very first reading of a room.</summary>
    [Range(0, int.MaxValue)] public int? ElectricOldIndex { get; init; }

    [Range(0, int.MaxValue)] public int? WaterOldIndex { get; init; }

    public RecordMeterReadingCommand ToCommand() =>
        new(RoomId, BillingMonth, ElectricNewIndex, WaterNewIndex, ElectricOldIndex, WaterOldIndex);
}

public sealed class GenerateBillRequest
{
    public Guid RoomId { get; init; }

    /// <example>2026-02</example>
    [Required, RegularExpression(@"^\d{4}-(0[1-9]|1[0-2])$", ErrorMessage = "BillingMonth must use the format yyyy-MM.")]
    public string BillingMonth { get; init; } = string.Empty;

    public GenerateBillCommand ToCommand() => new(RoomId, BillingMonth);
}

public sealed class RecordPaymentRequest
{
    public Guid StudentId { get; init; }

    /// <example>150000</example>
    [Range(1, 1_000_000_000)] public decimal Amount { get; init; }

    /// <example>BankTransfer</example>
    [Required, RegularExpression("^(?i)(Cash|BankTransfer)$", ErrorMessage = "Method must be Cash or BankTransfer.")]
    public string Method { get; init; } = string.Empty;

    /// <summary>Required when Method is BankTransfer.</summary>
    /// <example>FT26031512345</example>
    [StringLength(100)] public string? TransactionCode { get; init; }

    public RecordPaymentCommand ToCommand() => new(StudentId, Amount, Method, TransactionCode);
}

public sealed class CreateTariffRequest
{
    /// <example>Electric</example>
    [Required] public string UtilityType { get; init; } = string.Empty;

    /// <example>2026-01-01</example>
    public DateOnly EffectiveFrom { get; init; }

    [Required, MinLength(1)] public List<TariffTierRequest> Tiers { get; init; } = new();

    public CreateTariffCommand ToCommand() =>
        new(UtilityType, EffectiveFrom, Tiers.Select(t => new TariffTierInput(t.FromUnit, t.ToUnit, t.UnitPrice)).ToList());
}

public sealed class TariffTierRequest
{
    public decimal FromUnit { get; init; }
    public decimal? ToUnit { get; init; }
    public decimal UnitPrice { get; init; }
}
