using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class GatePassDomainTests
{
    private static readonly DateOnly EndDate = new(2027, 5, 31);
    private static readonly DateTime Now = new(2026, 12, 23, 3, 0, 0, DateTimeKind.Utc);

    private static GatePassQr NewQr() => new(Guid.NewGuid(), Guid.NewGuid(), "payload", "signature", EndDate);

    [Fact]
    public void Constructor_WhenCreated_ExpiresAtEndOfContractDayInVietnam()
    {
        // Arrange + Act
        var qr = NewQr();

        // Assert: hết ngày 31/05 giờ Việt Nam = 17:00 UTC cùng ngày
        qr.ExpiresAt.Should().Be(new DateTime(2027, 5, 31, 17, 0, 0, DateTimeKind.Utc));
    }

    [Fact]
    public void IsValid_WhenReachingExpiry_ReturnsFalse()
    {
        // Arrange
        var qr = NewQr();

        // Act
        var before = qr.IsValid(qr.ExpiresAt.AddSeconds(-1));
        var atExpiry = qr.IsValid(qr.ExpiresAt);

        // Assert
        before.Should().BeTrue();
        atExpiry.Should().BeFalse();
    }

    [Fact]
    public void RegisterScan_WhenRevoked_ThrowsQrExpiredOrRevoked()
    {
        // Arrange
        var qr = NewQr();
        qr.Revoke();

        // Act
        Action act = () => qr.RegisterScan(GateDirection.In, Now);

        // Assert
        act.Should().Throw<DomainException>().Which.ErrorCode.Should().Be("QR_EXPIRED_OR_REVOKED");
    }

    [Theory]
    [InlineData(GateDirection.In)]
    [InlineData(GateDirection.Out)]
    public void RegisterScan_WhenSameDirectionWithin60Seconds_ThrowsPassbackViolation(GateDirection direction)
    {
        // Arrange
        var qr = NewQr();
        qr.RegisterScan(direction, Now);

        // Act
        Action act = () => qr.RegisterScan(direction, Now.AddSeconds(59));

        // Assert
        act.Should().Throw<DomainException>().Which.ErrorCode.Should().Be("QR_PASSBACK_VIOLATION");
    }

    [Theory]
    [InlineData(GateDirection.In, 15, 31, true)]   // 22:31 giờ Việt Nam
    [InlineData(GateDirection.In, 15, 30, false)]  // đúng 22:30
    [InlineData(GateDirection.Out, 18, 0, false)]  // đi ra lúc 01:00
    public void Constructor_WhenLoggingScan_FlagsLateCurfew(GateDirection direction, int hour, int minute, bool expected)
    {
        // Arrange
        var scannedAt = new DateTime(2026, 12, 23, hour, minute, 0, DateTimeKind.Utc);

        // Act
        var log = new GateAccessLog(Guid.NewGuid(), Guid.NewGuid(), direction, scannedAt, new TimeOnly(22, 30));

        // Assert
        log.IsLateCurfew.Should().Be(expected);
    }
}
