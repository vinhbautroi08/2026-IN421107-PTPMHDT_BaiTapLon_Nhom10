using DormHub.Application.Features.Contracts;
using DormHub.Application.Shared;
using DormHub.Domain.Common;
using DormHub.Domain.Enums;
using FluentAssertions;
using Moq;
using Xunit;

namespace DormHub.Application.UnitTests.Contracts;

public class ContractQueryHandlerTests
{
    private readonly Mock<IContractReader> _reader = new();
    private readonly Mock<ICurrentUser> _currentUser = new();

    private readonly ContractDto _contract = new(Guid.NewGuid(), "HD-1", Guid.NewGuid(), "0024000001", "Test",
        Guid.NewGuid(), "A-101", new DateOnly(2026, 9, 1), new DateOnly(2027, 6, 30), 0m, ContractStatus.Active);

    private Task<ContractDto> GetById()
    {
        _reader.Setup(x => x.GetByIdAsync(_contract.Id, It.IsAny<CancellationToken>())).ReturnsAsync(_contract);
        return new GetContractByIdQueryHandler(_reader.Object, _currentUser.Object)
            .Handle(new GetContractByIdQuery(_contract.Id), CancellationToken.None);
    }

    [Fact]
    public async Task GetById_WhenOwnerStudent_ReturnsContract()
    {
        _currentUser.Setup(x => x.Role).Returns("Student");
        _currentUser.Setup(x => x.StudentId).Returns(_contract.StudentId);

        (await GetById()).Should().Be(_contract);
    }

    [Fact]
    public async Task GetById_WhenOtherStudent_ThrowsForbidden()
    {
        _currentUser.Setup(x => x.Role).Returns("Student");
        _currentUser.Setup(x => x.StudentId).Returns(Guid.NewGuid());

        var act = () => GetById();

        (await act.Should().ThrowAsync<DomainException>()).Which.ErrorCode.Should().Be("CONTRACT_FORBIDDEN");
    }
}
