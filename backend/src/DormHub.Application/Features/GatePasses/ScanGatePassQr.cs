using DormHub.Application.Common;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentValidation;
using MediatR;

namespace DormHub.Application.Features.GatePasses;

public record ScanGatePassQrCommand(string Token, GateDirection Direction, Guid GuardUserId) : IRequest<ScanResultDto>;

public record ScanResultDto(
    string StudentCode, string FullName, string BuildingName, string RoomNumber,
    GateDirection Direction, DateTime ScannedAt, bool IsLateCurfew, DateTime ExpiresAt);

public class ScanGatePassQrCommandValidator : AbstractValidator<ScanGatePassQrCommand>
{
    public ScanGatePassQrCommandValidator()
    {
        RuleFor(x => x.Token).NotEmpty().MaximumLength(300);
        RuleFor(x => x.Direction).IsInEnum();
        RuleFor(x => x.GuardUserId).NotEmpty();
    }
}

public class ScanGatePassQrCommandHandler(IGateRepository repository, IQrTokenGenerator generator, TimeProvider clock)
    : IRequestHandler<ScanGatePassQrCommand, ScanResultDto>
{
    public async Task<ScanResultDto> Handle(ScanGatePassQrCommand request, CancellationToken ct)
    {
        var token = request.Token.Trim();
        if (!generator.TryVerify(token, out var qrId)) throw DomainException.QrInvalid();

        var qr = await repository.FindQrAsync(qrId, ct);
        if (qr is null || qr.Token != token) throw DomainException.QrInvalid();

        var info = await repository.GetContractInfoAsync(qr.ContractId, ct);
        if (info is null || !info.IsActive)
            throw DomainException.QrExpiredOrRevoked("Hợp đồng nội trú không còn hiệu lực.");

        var now = clock.GetUtcNow().UtcDateTime;
        qr.RegisterScan(request.Direction, now);
        var log = new GateAccessLog(qr.Id, request.GuardUserId, request.Direction, now, info.CurfewTime);
        repository.AddLog(log);

        try { await repository.SaveChangesAsync(ct); }
        catch (ConcurrencyConflictException) { throw DomainException.PassbackViolation(); }

        return new ScanResultDto(info.StudentCode, info.FullName, info.BuildingName, info.RoomNumber,
            log.Direction, log.ScannedAt, log.IsLateCurfew, qr.ExpiresAt);
    }
}
