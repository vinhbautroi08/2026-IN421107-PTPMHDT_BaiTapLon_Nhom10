using Xunit;
using DormHub.Domain.Billing;

namespace DormHub.UnitTests.Billing;

public class BillingMonthTests
{
    private static readonly BillingMonth February = BillingMonth.Parse("2026-02");

    [Fact]
    public void Parse_ValidText_ReturnsYearAndMonth()
    {
        Assert.Equal(2026, February.Year);
        Assert.Equal(2, February.Month);
        Assert.Equal("2026-02", February.ToString());
    }

    [Theory]
    [InlineData("03/2026")]
    [InlineData("2026-13")]
    [InlineData("2026-3")]
    [InlineData("")]
    public void Parse_WrongFormat_ThrowsInvalidBillingMonth(string text)
    {
        var ex = Assert.Throws<InvalidBillingMonthException>(() => BillingMonth.Parse(text));

        Assert.Equal("INVALID_BILLING_MONTH", ex.ErrorCode);
    }

    [Fact]
    public void Parse_Null_ThrowsInvalidBillingMonth()
    {
        Assert.Throws<InvalidBillingMonthException>(() => BillingMonth.Parse(null));
    }

    [Fact]
    public void DaysInMonth_February2026_Is28()
    {
        Assert.Equal(28, February.DaysInMonth);
    }

    [Fact]
    public void DefaultDueDate_February_IsMarch10()
    {
        Assert.Equal(new DateOnly(2026, 3, 10), February.DefaultDueDate);
    }

    [Fact]
    public void DefaultDueDate_December_IsJanuary10OfNextYear()
    {
        Assert.Equal(new DateOnly(2027, 1, 10), BillingMonth.Parse("2026-12").DefaultDueDate);
    }

    [Theory]
    [InlineData("2026-01-15", "2026-03-10", 28)]   // covers the whole month
    [InlineData("2026-02-10", "2026-08-01", 19)]   // moves in on 10 February
    [InlineData("2025-09-01", "2026-02-05", 5)]    // leaves on 5 February
    [InlineData("2026-03-01", "2026-06-01", 0)]    // starts after the month
    public void OverlapDays_CountsDaysInsideTheMonthInclusively(string start, string end, int expectedDays)
    {
        var days = February.OverlapDays(DateOnly.Parse(start), DateOnly.Parse(end));

        Assert.Equal(expectedDays, days);
    }
}