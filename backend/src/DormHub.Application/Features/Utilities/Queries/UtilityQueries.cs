using DormHub.Application.Billing;
using DormHub.Application.Shared;
using MediatR;

namespace DormHub.Application.Features.Utilities.Queries;

/// <summary>Read side (AsNoTracking), implemented in Infrastructure.</summary>
public interface IUtilityReadRepository
{
    Task<IReadOnlyList<MeterReadingResult>> GetReadingsAsync(Guid? roomId, string? billingMonth, CancellationToken ct);
    Task<IReadOnlyList<UtilityBillDto>> GetBillsAsync(Guid? roomId, string? billingMonth, Guid? studentId, CancellationToken ct);
}

public sealed record GetMeterReadingsQuery(Guid? RoomId, string? BillingMonth) : IRequest<IReadOnlyList<MeterReadingResult>>;
public sealed record GetUtilityBillsQuery(Guid? RoomId, string? BillingMonth) : IRequest<IReadOnlyList<UtilityBillDto>>;
public sealed record GetMyUtilityBillsQuery : IRequest<IReadOnlyList<UtilityBillDto>>;
public sealed record GetUtilityBillByIdQuery(Guid Id) : IRequest<UtilityBillDto>;
public sealed record GetBillReceiptPdfQuery(Guid Id) : IRequest<byte[]>;
public sealed record GetTariffRatesQuery(string? UtilityType) : IRequest<IReadOnlyList<TariffDto>>;

public sealed class GetMeterReadingsQueryHandler(IUtilityReadRepository repository)
    : IRequestHandler<GetMeterReadingsQuery, IReadOnlyList<MeterReadingResult>>
{
    public Task<IReadOnlyList<MeterReadingResult>> Handle(GetMeterReadingsQuery request, CancellationToken ct) =>
        repository.GetReadingsAsync(request.RoomId, request.BillingMonth, ct);
}

public sealed class GetUtilityBillsQueryHandler(IUtilityReadRepository repository)
    : IRequestHandler<GetUtilityBillsQuery, IReadOnlyList<UtilityBillDto>>
{
    public Task<IReadOnlyList<UtilityBillDto>> Handle(GetUtilityBillsQuery request, CancellationToken ct) =>
        repository.GetBillsAsync(request.RoomId, request.BillingMonth, null, ct);
}

public sealed class GetMyUtilityBillsQueryHandler(IUtilityReadRepository repository, ICurrentUser currentUser)
    : IRequestHandler<GetMyUtilityBillsQuery, IReadOnlyList<UtilityBillDto>>
{
    public async Task<IReadOnlyList<UtilityBillDto>> Handle(GetMyUtilityBillsQuery request, CancellationToken ct)
    {
        if (currentUser.StudentId is not { } studentId) return [];
        var bills = await repository.GetBillsAsync(null, null, studentId, ct);
        // A student only receives their own share (anti-IDOR).
        return bills.Select(b => b with { Shares = b.Shares.Where(s => s.StudentId == studentId).ToList() }).ToList();
    }
}

public sealed class GetUtilityBillByIdQueryHandler(UtilityBillingService service)
    : IRequestHandler<GetUtilityBillByIdQuery, UtilityBillDto>
{
    public Task<UtilityBillDto> Handle(GetUtilityBillByIdQuery request, CancellationToken ct) =>
        service.GetAsync(request.Id, ct);
}

public sealed class GetBillReceiptPdfQueryHandler(UtilityBillingService service)
    : IRequestHandler<GetBillReceiptPdfQuery, byte[]>
{
    public Task<byte[]> Handle(GetBillReceiptPdfQuery request, CancellationToken ct) =>
        service.GetReceiptPdfAsync(request.Id, ct);
}

public sealed class GetTariffRatesQueryHandler(TariffService service)
    : IRequestHandler<GetTariffRatesQuery, IReadOnlyList<TariffDto>>
{
    public Task<IReadOnlyList<TariffDto>> Handle(GetTariffRatesQuery request, CancellationToken ct) =>
        service.ListAsync(request.UtilityType, ct);
}
