using DormHub.Application.Features.Catalog;
using DormHub.Application.Features.Rooms;
using DormHub.Application.Features.Students;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests.Catalog;

public class CatalogHandlerTests
{
    private readonly Mock<ICatalogRepository> _repository = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();

    [Fact]
    public async Task CreateRoom_WhenValid_UsesBuildingGenderPolicy()
    {
        var building = Building.Create("A", "Block A", GenderType.Female, new TimeOnly(22, 30));
        _repository.Setup(x => x.GetBuildingAsync(building.Id, It.IsAny<CancellationToken>())).ReturnsAsync(building);
        Room? added = null;
        _repository.Setup(x => x.Add(It.IsAny<Room>())).Callback<Room>(r => added = r);

        await new CreateRoomCommandHandler(_repository.Object, _unitOfWork.Object)
            .Handle(new CreateRoomCommand(building.Id, "A-101", 4, 1_000_000m), CancellationToken.None);

        added!.GenderType.Should().Be(GenderType.Female);
    }

    [Fact]
    public async Task CreateRoom_WhenBuildingNotFound_ThrowsNotFoundException()
    {
        var act = () => new CreateRoomCommandHandler(_repository.Object, _unitOfWork.Object)
            .Handle(new CreateRoomCommand(Guid.NewGuid(), "A-101", 4, 0m), CancellationToken.None);

        await act.Should().ThrowAsync<NotFoundException>();
    }

    [Fact]
    public async Task UpdateRoomStatus_WhenFullButHasSpace_Throws()
    {
        var room = Room.Create(Guid.NewGuid(), "A-101", 4, GenderType.Male, 0m);
        _repository.Setup(x => x.GetRoomAsync(room.Id, It.IsAny<CancellationToken>())).ReturnsAsync(room);

        var act = () => new UpdateRoomStatusCommandHandler(_repository.Object, _unitOfWork.Object)
            .Handle(new UpdateRoomStatusCommand(room.Id, RoomStatus.Full), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
    }

    [Fact]
    public async Task CreateStudent_WhenCodeExists_ThrowsAndDoesNotSave()
    {
        _repository.Setup(x => x.StudentCodeExistsAsync("0024000001", It.IsAny<CancellationToken>())).ReturnsAsync(true);

        var act = () => new CreateStudentCommandHandler(_repository.Object, _unitOfWork.Object).Handle(
            new CreateStudentCommand(Guid.NewGuid(), "0024000001", "Test", GenderType.Male, "IT",
                "0900000000", "000000000000"), CancellationToken.None);

        await act.Should().ThrowAsync<DomainException>();
        _unitOfWork.Verify(x => x.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }
}
