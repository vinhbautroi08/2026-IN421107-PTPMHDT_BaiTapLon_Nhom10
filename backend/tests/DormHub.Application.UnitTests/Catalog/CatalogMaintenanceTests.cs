using DormHub.Application.Features.Catalog;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests.Catalog;

public class CatalogMaintenanceTests
{
    private readonly Mock<ICatalogMaintenance> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Room _room = Room.Create(Guid.NewGuid(), "A-101", 4, GenderType.Male, 0m);

    private CatalogMaintenanceHandler Handler()
    {
        _repository.Setup(x => x.GetRoomAsync(_room.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_room);
        return new CatalogMaintenanceHandler(_repository.Object, _unitOfWork.Object);
    }

    [Fact]
    public async Task UpdateRoom_WhenCapacityBelowOccupancy_Throws()
    {
        _room.IncrementOccupancy(GenderType.Male);
        _room.IncrementOccupancy(GenderType.Male);

        var act = () => Handler().Handle(new UpdateRoomCommand(_room.Id, 1, 0m), CancellationToken.None);

        await act.Should().ThrowAsync<RoomCapacityExceededException>();
    }

    [Fact]
    public async Task DeleteRoom_WhenHasContracts_ThrowsAndKeepsRoom()
    {
        _repository.Setup(x => x.RoomHasContractsAsync(_room.Id, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => Handler().Handle(new DeleteRoomCommand(_room.Id), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _repository.Verify(x => x.Remove(It.IsAny<object>()), Times.Never);
    }
}
