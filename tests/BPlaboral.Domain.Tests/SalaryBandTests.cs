using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

public sealed class SalaryBandTests
{
    private static SalaryBand Band() => new("I", 1000.00m, 1900.00m, 3610.00m);

    [Fact]
    public void SalaryEqualToMinimum_BelongsToBand()
    {
        Assert.True(Band().Contains(1000.00m));
    }

    [Fact]
    public void SalaryEqualToMaximum_BelongsToBand()
    {
        Assert.True(Band().Contains(3610.00m));
    }

    [Fact]
    public void SalaryOneCentBelowMinimum_DoesNotBelong()
    {
        Assert.False(Band().Contains(999.99m));
    }

    [Fact]
    public void SalaryOneCentAboveMaximum_DoesNotBelong()
    {
        Assert.False(Band().Contains(3610.01m));
    }

    [Fact]
    public void SalaryOneUnitOutside_DoesNotBelong()
    {
        Assert.False(Band().Contains(999m));
        Assert.False(Band().Contains(3611m));
    }

    [Fact]
    public void SalaryInsideBand_Belongs()
    {
        Assert.True(Band().Contains(1900.00m));
        Assert.True(Band().Contains(2500.00m));
    }

    [Fact]
    public void Width_IsMaximumMinusMinimum()
    {
        Assert.Equal(2610.00m, Band().Width);
    }

    [Theory]
    [InlineData(BandLimit.Minimum, 1000.00)]
    [InlineData(BandLimit.Midpoint, 1900.00)]
    [InlineData(BandLimit.Maximum, 3610.00)]
    public void ValueOf_ReturnsLimit(BandLimit limit, double expected)
    {
        Assert.Equal((decimal)expected, Band().ValueOf(limit));
    }

    [Fact]
    public void DifferenceFrom_RoundsToTwoDecimals()
    {
        Assert.Equal(100.01m, Band().DifferenceFrom(BandLimit.Minimum, 1100.005m));
        Assert.Equal(-1000.00m, Band().DifferenceFrom(BandLimit.Maximum, 2610.00m));
    }

    [Fact]
    public void MinimumGreaterThanMidpoint_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => new SalaryBand("I", 1900m, 1000m, 3610m));
    }

    [Fact]
    public void MidpointGreaterThanMaximum_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => new SalaryBand("I", 1000m, 3610m, 1900m));
    }

    [Fact]
    public void NegativeMinimum_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => new SalaryBand("I", -1m, 0m, 0m));
    }

    [Fact]
    public void FlatBand_WithEqualLimits_IsValid()
    {
        var band = new SalaryBand("I", 500m, 500m, 500m);

        Assert.True(band.Contains(500m));
        Assert.False(band.Contains(500.01m));
    }
}
