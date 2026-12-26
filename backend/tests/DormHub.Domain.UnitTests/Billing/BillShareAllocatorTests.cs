using Xunit;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class BillShareAllocatorTests
{
    private static readonly Guid S1 = Guid.NewGuid();
    private static readonly Guid S2 = Guid.NewGuid();
    private static readonly Guid S3 = Guid.NewGuid();

    [Fact]
    public void Allocate_EqualDaysAndNotDivisible_SharesAddUpAndFirstStudentGetsTheExtraDong()
    {
        var result = BillShareAllocator.Allocate(100_000,
            new[] { new ResidentStay(S1, 28), new ResidentStay(S2, 28), new ResidentStay(S3, 28) });

        Assert.Equal(100_000m, result.Sum(a => a.Amount));
        Assert.Equal(33_334m, result[0].Amount);
        Assert.Equal(33_333m, result[1].Amount);
        Assert.Equal(33_333m, result[2].Amount);
    }

    [Fact]
    public void Allocate_UnequalDays_SplitsInProportionToDays()
    {
        var result = BillShareAllocator.Allocate(600_000,
            new[] { new ResidentStay(S1, 30), new ResidentStay(S2, 30), new ResidentStay(S3, 15) });

        Assert.Equal(240_000m, result[0].Amount);
        Assert.Equal(240_000m, result[1].Amount);
        Assert.Equal(120_000m, result[2].Amount);
    }

    [Fact]
    public void Allocate_SameStudentTwice_MergesDaysIntoOneShare()
    {
        var result = BillShareAllocator.Allocate(90_000,
            new[] { new ResidentStay(S1, 10), new ResidentStay(S1, 20), new ResidentStay(S2, 30) });

        Assert.Equal(2, result.Count);
        Assert.Equal(30, result[0].Days);
        Assert.Equal(45_000m, result[0].Amount);
    }

    [Fact]
    public void Allocate_StudentWithZeroDays_IsIgnored()
    {
        var result = BillShareAllocator.Allocate(1000, new[] { new ResidentStay(S1, 5), new ResidentStay(S2, 0) });

        Assert.Single(result);
    }

    [Fact]
    public void Allocate_SingleStudent_PaysTheWholeAmount()
    {
        var result = BillShareAllocator.Allocate(777_777, new[] { new ResidentStay(S1, 3) });

        Assert.Equal(777_777m, result[0].Amount);
    }

    [Fact]
    public void Allocate_NoStudents_ThrowsNoActiveResidents()
    {
        var ex = Assert.Throws<NoActiveResidentsException>(
            () => BillShareAllocator.Allocate(1000, Array.Empty<ResidentStay>()));

        Assert.Equal("NO_ACTIVE_RESIDENTS", ex.ErrorCode);
    }

    [Fact]
    public void Allocate_AllStudentsHaveZeroDays_ThrowsNoActiveResidents()
    {
        Assert.Throws<NoActiveResidentsException>(
            () => BillShareAllocator.Allocate(1000, new[] { new ResidentStay(S1, 0) }));
    }

    [Fact]
    public void Allocate_ManyRandomCases_AlwaysAddsUpToTheTotal()
    {
        var random = new Random(7);
        for (var i = 0; i < 500; i++)
        {
            var stays = Enumerable.Range(0, random.Next(1, 9))
                .Select(_ => new ResidentStay(Guid.NewGuid(), random.Next(1, 32))).ToList();
            var total = random.Next(0, 5_000_000);

            var result = BillShareAllocator.Allocate(total, stays);

            Assert.Equal((decimal)total, result.Sum(a => a.Amount));
            Assert.True(result.All(a => a.Amount >= 0));
        }
    }
}