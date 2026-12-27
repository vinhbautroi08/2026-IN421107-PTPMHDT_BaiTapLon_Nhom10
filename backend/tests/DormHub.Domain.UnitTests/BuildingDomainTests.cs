using System;
using System.Collections.Generic;
using System.Text;

using DormHub.Domain.Entities;
using DormHub.Domain.Enums;
using FluentAssertions;
using Xunit;

namespace DormHub.Domain.UnitTests;

public class BuildingDomainTests
{
    [Fact]
    public void Create_WhenCodeIsBlank_ThrowsArgumentException()
    {
        var act = () => Building.Create("  ", "Tòa A", GenderType.Male, new TimeOnly(22, 0));

        act.Should().Throw<ArgumentException>();
    }

    [Fact]
    public void Create_WhenCodeIsLowercase_StoresCodeInUppercase()
    {
        var building = Building.Create("a1", "Tòa A", GenderType.Male, new TimeOnly(22, 0));

        building.Code.Should().Be("A1");
    }

    [Fact]
    public void ChangeCurfew_WhenCalled_UpdatesCurfewTime()
    {
        var building = Building.Create("A1", "Tòa A", GenderType.Male, new TimeOnly(22, 0));

        building.ChangeCurfew(new TimeOnly(23, 0));

        building.CurfewTime.Should().Be(new TimeOnly(23, 0));
    }
}
