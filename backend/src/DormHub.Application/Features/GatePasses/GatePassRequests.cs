using DormHub.Application.Common;
using DormHub.Domain.Common;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.GatePasses;

public record MyGatePassDto(
    string Token, string QrImageBase64, string StudentCode, string FullName,
    string BuildingName, string RoomNumber, DateOnly ContractEndDate, DateTime ExpiresAt, int DaysLeft);

public record GetMyGatePassQrQuery(Guid UserId) : IRequest<MyGatePassDto>;

public class GetMyGatePassQrQueryHandler(
    IGateRepository repository, QrIssuer issuer, IQrImageRenderer renderer, TimeProvider clock)
    : IRequestHandler<GetMyGatePassQrQuery, MyGatePassDto>
{
    public async Task<MyGatePassDto> Handle(GetMyGatePassQrQuery request, CancellationToken ct)
    {
        var info = await repository.GetActiveContractByUserAsync(request.UserId, ct)
            ?? throw new DomainException("ACTIVE_CONTRACT_NOT_FOUND", "Bạn chưa có hợp đồng nội trú hiệu lực.", ErrorKind.NotFound);

        var now = clock.GetUtcNow().UtcDateTime;
        var qr = (await repository.GetUnrevokedQrsAsync(info.ContractId, ct)).FirstOrDefault()
            // Hợp đồng có sẵn nhưng chưa từng nhận event tạo QR
            ?? await issuer.ReissueAsync(info.ContractId, info.EndDate, ct);

        if (!qr.IsValid(now)) throw DomainException.QrExpiredOrRevoked("Mã QR đã hết hạn.");

        var today = DateOnly.FromDateTime(VietnamTime.ToLocal(now));
        return new MyGatePassDto(qr.Token, renderer.RenderPngBase64(qr.Token), info.StudentCode, info.FullName,
            info.BuildingName, info.RoomNumber, info.EndDate, qr.ExpiresAt, info.EndDate.DayNumber - today.DayNumber);
    }
}

public record RegenerateGatePassQrCommand(Guid ContractId) : IRequest;

public class RegenerateGatePassQrCommandHandler(IGateRepository repository, QrIssuer issuer)
    : IRequestHandler<RegenerateGatePassQrCommand>
{
    public async Task Handle(RegenerateGatePassQrCommand request, CancellationToken ct)
    {
        var info = await repository.GetContractInfoAsync(request.ContractId, ct);
        if (info is null || !info.IsActive)
            throw new DomainException("ACTIVE_CONTRACT_NOT_FOUND", "Không tìm thấy hợp đồng đang hiệu lực.", ErrorKind.NotFound);
        await issuer.ReissueAsync(info.ContractId, info.EndDate, ct);
    }
}

/// <summary>StudentUserId = null: xem tất cả (Admin/Manager). Controller tự gán cho Student để chống IDOR.</summary>
public record GetGateAccessLogsQuery(Guid? StudentUserId, bool LateOnly = false, int Page = 1, int PageSize = 10)
    : IRequest<PagedResult<GateLogDto>>;

public class GetGateAccessLogsQueryValidator : AbstractValidator<GetGateAccessLogsQuery>
{
    public GetGateAccessLogsQueryValidator()
    {
        RuleFor(x => x.Page).InclusiveBetween(1, 100000);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 100);
    }
}

public class GetGateAccessLogsQueryHandler(IGateRepository repository)
    : IRequestHandler<GetGateAccessLogsQuery, PagedResult<GateLogDto>>
{
    public Task<PagedResult<GateLogDto>> Handle(GetGateAccessLogsQuery q, CancellationToken ct) =>
        repository.GetLogsAsync(q.StudentUserId, q.LateOnly, q.Page, q.PageSize, ct);
}
