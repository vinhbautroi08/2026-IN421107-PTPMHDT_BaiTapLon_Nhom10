using DormHub.Domain.Entities;
using DormHub.Domain.Enums;

namespace DormHub.Application.Common;

public record ContractGateInfo(
    Guid ContractId, Guid StudentUserId, string StudentCode, string FullName,
    string BuildingName, string RoomNumber, TimeOnly CurfewTime, DateOnly EndDate, bool IsActive);

public record GateLogDto(
    Guid Id, string StudentCode, string FullName, string RoomNumber,
    GateDirection Direction, DateTime ScannedAt, bool IsLateCurfew);

public record PagedResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);

public record RoomStat(string BuildingName, int MaxCapacity, int CurrentOccupancy);
public record BillStat(string BillingMonth, decimal TotalAmount, decimal PaidAmount);
public record LateEntry(string StudentCode, string FullName, DateTime ScannedAt);

public interface IGateRepository
{
    Task<GatePassQr?> FindQrAsync(Guid qrId, CancellationToken ct);
    Task<IReadOnlyList<GatePassQr>> GetUnrevokedQrsAsync(Guid contractId, CancellationToken ct);
    Task<ContractGateInfo?> GetContractInfoAsync(Guid contractId, CancellationToken ct);
    Task<ContractGateInfo?> GetActiveContractByUserAsync(Guid userId, CancellationToken ct);
    Task<PagedResult<GateLogDto>> GetLogsAsync(Guid? studentUserId, bool lateOnly, int page, int pageSize, CancellationToken ct);
    void AddQr(GatePassQr qr);
    void AddLog(GateAccessLog log);
    /// <summary>Ném <see cref="ConcurrencyConflictException"/> nếu bản ghi QR bị request khác sửa trước.</summary>
    Task SaveChangesAsync(CancellationToken ct);
}

public interface IDashboardReader
{
    Task<IReadOnlyList<RoomStat>> GetRoomsAsync(CancellationToken ct);
    Task<IReadOnlyList<BillStat>> GetBillsAsync(string fromMonth, CancellationToken ct);
    Task<IReadOnlyList<LateEntry>> GetLateEntriesAsync(DateTime sinceUtc, CancellationToken ct);
}

public sealed class ConcurrencyConflictException(Exception? inner = null) : Exception("Concurrency conflict", inner);

public interface IQrTokenGenerator
{
    (string Payload, string Signature) Generate(Guid qrId, Guid contractId);
    bool TryVerify(string token, out Guid qrId);
}

public interface IQrImageRenderer
{
    string RenderPngBase64(string content);
}
