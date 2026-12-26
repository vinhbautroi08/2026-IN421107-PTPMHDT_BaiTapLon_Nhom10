using DormHub.Application.Common;
using DormHub.Application.Features.Contracts;
using DormHub.Application.Features.Dashboard;
using DormHub.Application.Features.GatePasses;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using DormHub.Infrastructure.Security;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests;

public class FakeClock(DateTime utc) : TimeProvider
{
    public DateTime Utc { get; set; } = utc;
    public override DateTimeOffset GetUtcNow() => new(Utc, TimeSpan.Zero);
}

public class GateAccessHandlerTests
{
    // 10:00 giờ Việt Nam
    private static readonly DateTime Morning = new(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc);

    private readonly Mock<IGateRepository> _repo = new();
    private readonly HmacQrTokenGenerator _generator = new("unit-test-secret-unit-test-secret-1234");
    private readonly FakeClock _clock = new(Morning);
    private readonly Guid _contractId = Guid.NewGuid();
    private readonly GatePassQr _qr;

    public GateAccessHandlerTests()
    {
        var id = Guid.NewGuid();
        var (payload, signature) = _generator.Generate(id, _contractId);
        _qr = new GatePassQr(id, _contractId, payload, signature, new DateOnly(2027, 5, 31));
        _repo.Setup(r => r.FindQrAsync(id, It.IsAny<CancellationToken>())).ReturnsAsync(_qr);
        _repo.Setup(r => r.GetUnrevokedQrsAsync(_contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(() => _qr.IsRevoked ? [] : [_qr]);
        SetContract(active: true);
    }

    private void SetContract(bool active) =>
        _repo.Setup(r => r.GetContractInfoAsync(_contractId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ContractGateInfo(_contractId, Guid.NewGuid(), "SV001", "Test Student",
                "A", "A-204", new TimeOnly(22, 30), new DateOnly(2027, 5, 31), active));

    private Task<ScanResultDto> Scan(GateDirection direction = GateDirection.In, string? token = null) =>
        new ScanGatePassQrCommandHandler(_repo.Object, _generator, _clock)
            .Handle(new ScanGatePassQrCommand(token ?? _qr.Token, direction, Guid.NewGuid()), default);

    private static async Task ShouldFail(Func<Task> act, string code) =>
        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be(code);

    [Fact]
    public async Task Handle_WhenQrIsValid_LogsAccess()
    {
        var result = await Scan();
        result.IsLateCurfew.Should().BeFalse();
        _repo.Verify(r => r.AddLog(It.IsAny<GateAccessLog>()), Times.Once);
    }

    [Fact]
    public Task Handle_WhenSignatureIsTampered_ThrowsInvalidSignature() =>
        ShouldFail(() => Scan(token: _qr.Token[..^2] + "xx"), "QR_INVALID_SIGNATURE");

    [Theory]
    [InlineData("")]
    [InlineData("abc")]
    [InlineData("a.b.c")]
    [InlineData("!!!.???")]
    public Task Handle_WhenTokenIsGarbage_ThrowsInvalidSignature(string token) =>
        ShouldFail(() => Scan(token: token), "QR_INVALID_SIGNATURE");

    [Fact]
    public Task Handle_WhenQrIsRevoked_ThrowsQrExpiredOrRevoked()
    {
        _qr.Revoke();
        return ShouldFail(() => Scan(), "QR_EXPIRED_OR_REVOKED");
    }

    [Fact]
    public Task Handle_WhenContractIsInactive_ThrowsQrExpiredOrRevoked()
    {
        SetContract(active: false);
        return ShouldFail(() => Scan(), "QR_EXPIRED_OR_REVOKED");
    }

    [Fact]
    public Task Handle_WhenQrIsExpired_ThrowsQrExpiredOrRevoked()
    {
        _clock.Utc = VietnamTime.EndOfDayUtc(new DateOnly(2027, 5, 31));
        return ShouldFail(() => Scan(), "QR_EXPIRED_OR_REVOKED");
    }

    [Fact]
    public async Task Handle_WhenSameDirectionWithin60Seconds_ThrowsPassbackViolation()
    {
        await Scan();
        _clock.Utc = Morning.AddSeconds(59);
        await ShouldFail(() => Scan(), "QR_PASSBACK_VIOLATION");
    }

    [Fact]
    public async Task Handle_WhenOppositeDirectionOrAfter60Seconds_Succeeds()
    {
        await Scan();
        await Scan(GateDirection.Out);
        _clock.Utc = Morning.AddSeconds(60);
        await Scan();
        _repo.Verify(r => r.AddLog(It.IsAny<GateAccessLog>()), Times.Exactly(3));
    }

    [Fact]
    public async Task Handle_WhenConcurrentScanWins_ThrowsPassbackViolation()
    {
        _repo.Setup(r => r.SaveChangesAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new ConcurrencyConflictException());
        await ShouldFail(() => Scan(), "QR_PASSBACK_VIOLATION");
    }

    [Theory]
    [InlineData(15, 30, GateDirection.In, false)]  // 22:30 VN
    [InlineData(15, 31, GateDirection.In, true)]   // 22:31
    [InlineData(18, 0, GateDirection.In, true)]    // 01:00
    [InlineData(22, 0, GateDirection.In, false)]   // 05:00
    [InlineData(16, 0, GateDirection.Out, false)]  // đi ra không tính trễ
    public async Task Handle_WhenScanned_FlagsCurfewByVietnamTime(int utcHour, int utcMinute, GateDirection direction, bool late)
    {
        _clock.Utc = new DateTime(2026, 12, 23, utcHour, utcMinute, 0, DateTimeKind.Utc);
        (await Scan(direction)).IsLateCurfew.Should().Be(late);
    }

    [Fact]
    public async Task Handle_WhenContractRenewed_ExtendsExpiry()
    {
        var end = new DateOnly(2027, 8, 31);
        await new SyncQrOnContractRenewed(_repo.Object).Handle(new ContractRenewedEvent(_contractId, end), default);
        _qr.ExpiresAt.Should().Be(VietnamTime.EndOfDayUtc(end));
    }

    [Fact]
    public async Task Handle_WhenContractTerminated_RevokesQr()
    {
        await new RevokeQrOnContractTerminated(new QrIssuer(_repo.Object, _generator))
            .Handle(new ContractTerminatedEvent(_contractId), default);
        _qr.IsRevoked.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_WhenRoomTransferred_RevokesOldAndIssuesNewQr()
    {
        await new ReissueQrOnRoomTransferred(new QrIssuer(_repo.Object, _generator))
            .Handle(new ContractRoomTransferredEvent(_contractId, new DateOnly(2027, 5, 31)), default);
        _qr.IsRevoked.Should().BeTrue();
        _repo.Verify(r => r.AddQr(It.Is<GatePassQr>(q => q.Id != _qr.Id)), Times.Once);
    }

    [Fact]
    public async Task Handle_WhenDataExists_SummarizesDashboard()
    {
        var reader = new Mock<IDashboardReader>();
        reader.Setup(r => r.GetRoomsAsync(default)).ReturnsAsync([new RoomStat("A", 4, 3), new RoomStat("A", 4, 1)]);
        reader.Setup(r => r.GetBillsAsync("2026-07", default)).ReturnsAsync([new BillStat("2026-12", 500, 200)]);
        reader.Setup(r => r.GetLateEntriesAsync(Morning.AddDays(-30), default))
            .ReturnsAsync([new LateEntry("SV001", "Test", Morning), new LateEntry("SV001", "Test", Morning)]);

        var summary = await new GetDashboardSummaryQueryHandler(reader.Object, _clock).Handle(new(), default);

        summary.OccupancyRate.Should().Be(50);
        summary.TotalCollected.Should().Be(200);
        summary.TotalOutstanding.Should().Be(300);
        summary.TopViolators.Should().ContainSingle().Which.Count.Should().Be(2);
    }
}
