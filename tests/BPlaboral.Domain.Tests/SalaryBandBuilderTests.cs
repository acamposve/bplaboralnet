using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

public sealed class SalaryBandBuilderTests
{
    [Fact]
    public void BuildMonthly_FirstGrade_UsesBaseAndCascadesMidpointAndMaximum()
    {
        var band = SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 1)[0];

        Assert.Equal("I", band.Grade);
        Assert.Equal(1000.00m, band.Minimum);
        Assert.Equal(1900.00m, band.Midpoint);
        Assert.Equal(3610.00m, band.Maximum);
    }

    [Fact]
    public void BuildMonthly_FourGrades_FollowsCompoundProgression()
    {
        var bands = SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 4);

        Assert.Equal(4, bands.Count);

        Assert.Equal(1000.00m, bands[0].Minimum);
        Assert.Equal(1900.00m, bands[0].Midpoint);
        Assert.Equal(3610.00m, bands[0].Maximum);

        Assert.Equal(1500.00m, bands[1].Minimum);
        Assert.Equal(2850.00m, bands[1].Midpoint);
        Assert.Equal(5415.00m, bands[1].Maximum);

        Assert.Equal(2250.00m, bands[2].Minimum);
        Assert.Equal(4275.00m, bands[2].Midpoint);
        Assert.Equal(8122.50m, bands[2].Maximum);

        Assert.Equal(3375.00m, bands[3].Minimum);
        Assert.Equal(6412.50m, bands[3].Midpoint);
        Assert.Equal(12183.75m, bands[3].Maximum);
    }

    [Fact]
    public void BuildMonthly_WithZeroIncrements_KeepsAllGradesAtBase()
    {
        var bands = SalaryBandBuilder.BuildMonthly(800m, 0m, 0m, 3);

        Assert.All(bands, band =>
        {
            Assert.Equal(800.00m, band.Minimum);
            Assert.Equal(800.00m, band.Midpoint);
            Assert.Equal(800.00m, band.Maximum);
        });
    }

    [Fact]
    public void BuildMonthly_RoundsHalfAwayFromZero()
    {
        var band = SalaryBandBuilder.BuildMonthly(100.555m, 0m, 0m, 1)[0];

        Assert.Equal(100.56m, band.Minimum);
    }

    [Fact]
    public void BuildMonthly_RoundsMidpointBeforeComputingMaximum()
    {
        // base 10, pasos 33.333%: medio = 10 + 3.3333 = 13.3333 -> 13.33;
        // máximo = 13.33 + 13.33*0.33333 = 17.7732... -> 17.77
        var band = SalaryBandBuilder.BuildMonthly(10m, 0m, 33.333m, 1)[0];

        Assert.Equal(10.00m, band.Minimum);
        Assert.Equal(13.33m, band.Midpoint);
        Assert.Equal(17.77m, band.Maximum);
    }

    [Fact]
    public void BuildMonthly_TwelveGrades_LabelsAreRomanNumerals()
    {
        var bands = SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 12);

        Assert.Equal("I", bands[0].Grade);
        Assert.Equal("IV", bands[3].Grade);
        Assert.Equal("IX", bands[8].Grade);
        Assert.Equal("XII", bands[11].Grade);
    }

    [Fact]
    public void BuildMonthly_WithZeroGrades_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 0));
    }

    [Fact]
    public void BuildMonthly_WithNegativeBase_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => SalaryBandBuilder.BuildMonthly(-1m, 50m, 90m, 4));
    }

    [Fact]
    public void BuildMonthly_WithNegativeIncrement_Throws()
    {
        Assert.Throws<InvalidSalaryBandException>(() => SalaryBandBuilder.BuildMonthly(1000m, -50m, 90m, 4));
        Assert.Throws<InvalidSalaryBandException>(() => SalaryBandBuilder.BuildMonthly(1000m, 50m, -90m, 4));
    }

    [Fact]
    public void BuildAnnualPreservingLegacyBase_FirstGradeUsesMonthlyBasesAsInTheOriginal()
    {
        var monthly = SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 4);
        var annual = SalaryBandBuilder.BuildAnnualPreservingLegacyBase(monthly, 12000m, 50m, 90m);

        // Comportamiento literal de app/matriz-resultados/class.crud.php:147-148:
        // medio_anual = minimo_anual + minimo_mensual * paso; maximo_anual = medio_anual + medio_mensual * paso
        Assert.Equal(12000.00m, annual[0].Minimum);
        Assert.Equal(12900.00m, annual[0].Midpoint);
        Assert.Equal(14610.00m, annual[0].Maximum);
    }

    [Fact]
    public void BuildAnnualPreservingLegacyBase_LaterGradesUseAnnualBases()
    {
        var monthly = SalaryBandBuilder.BuildMonthly(1000m, 50m, 90m, 4);
        var annual = SalaryBandBuilder.BuildAnnualPreservingLegacyBase(monthly, 12000m, 50m, 90m);

        Assert.Equal(18000.00m, annual[1].Minimum);
        Assert.Equal(34200.00m, annual[1].Midpoint);
        Assert.Equal(64980.00m, annual[1].Maximum);
    }

    [Fact]
    public void BuildAnnualPreservingLegacyBase_WithEmptyMonthlyBands_Throws()
    {
        Assert.Throws<ArgumentException>(() => SalaryBandBuilder.BuildAnnualPreservingLegacyBase([], 12000m, 50m, 90m));
    }

    [Theory]
    [InlineData(1, "I")]
    [InlineData(4, "IV")]
    [InlineData(9, "IX")]
    [InlineData(14, "XIV")]
    [InlineData(20, "XX")]
    public void GradeLabel_UsesRomanNumerals(int number, string expected)
    {
        Assert.Equal(expected, SalaryBandBuilder.GradeLabel(number));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(31)]
    public void GradeLabel_OutOfRange_Throws(int number)
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => SalaryBandBuilder.GradeLabel(number));
    }
}
