using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Entities;
using DormHub.Domain.Events;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class ContractEventTests
{
    private static readonly DateOnly StartDate = new(2026, 9, 1);
    private static readonly DateOnly EndDate = new(2027, 6, 30);

    [Fact]
    public void Create_WhenValid_RaisesContractCreatedEvent()
    {
        var contract = Contract.Create(Guid.NewGuid(), Guid.NewGuid(), StartDate, EndDate, 1_000_000m);

        contract.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<ContractCreatedEvent>();
    }

    [Fact]
    public void Renew_WhenValid_RaisesContractRenewedEvent()
    {
        var contract = Contract.Create(Guid.NewGuid(), Guid.NewGuid(), StartDate, EndDate, 1_000_000m);
        contract.ClearDomainEvents();

        contract.Renew(new DateOnly(2027, 12, 31));

        contract.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<ContractRenewedEvent>();
    }

    [Fact]
    public void MoveToRoom_WhenValid_RaisesContractRoomTransferredEvent()
    {
        var contract = Contract.Create(Guid.NewGuid(), Guid.NewGuid(), StartDate, EndDate, 1_000_000m);
        contract.ClearDomainEvents();

        contract.MoveToRoom(Guid.NewGuid());

        contract.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<ContractRoomTransferredEvent>();
    }

    [Fact]
    public void Terminate_WhenActive_RaisesContractTerminatedEvent()
    {
        var contract = Contract.Create(Guid.NewGuid(), Guid.NewGuid(), StartDate, EndDate, 1_000_000m);
        contract.ClearDomainEvents();

        contract.Terminate(hasUnpaidBills: false);

        contract.DomainEvents.Should().ContainSingle()
                .Which.Should().BeOfType<ContractTerminatedEvent>();
    }
}
