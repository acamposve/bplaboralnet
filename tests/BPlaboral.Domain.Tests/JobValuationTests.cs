using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

public sealed class JobValuationTests
{
    [Fact]
    public void Administrative_WithFourteenFactors_SumsAllFactors()
    {
        var valuation = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMinimum());

        Assert.Equal(14, valuation.Scheme.FactorCount);
        Assert.Equal(234, valuation.TotalScore);
    }

    [Fact]
    public void Administrative_AtMaximumOfEveryFactor_ReachesOneThousand()
    {
        var valuation = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMaximum());

        Assert.Equal(1000, valuation.TotalScore);
        Assert.True(valuation.MeetsDetailedMinimumScore);
    }

    [Fact]
    public void PlantWorkshop_WithTwelveFactors_SumsAllFactors()
    {
        var valuation = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMinimum());

        Assert.Equal(12, valuation.Scheme.FactorCount);
        Assert.Equal(299, valuation.TotalScore);
    }

    [Fact]
    public void PlantWorkshop_AtMaximumOfEveryFactor_ReachesOneThousand()
    {
        var valuation = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMaximum());

        Assert.Equal(1000, valuation.TotalScore);
    }

    [Fact]
    public void AdministrativeMinimumSum_MeetsDetailedMinimumOf230()
    {
        var valuation = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMinimum());

        Assert.Equal(230, valuation.DetailedMinimumScore);
        Assert.True(valuation.MeetsDetailedMinimumScore);
    }

    [Fact]
    public void PlantWorkshopMinimumSum_MeetsDetailedMinimumOf290()
    {
        var valuation = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMinimum());

        Assert.Equal(290, valuation.DetailedMinimumScore);
        Assert.True(valuation.MeetsDetailedMinimumScore);
    }

    [Fact]
    public void Administrative_WithThirteenFactors_ThrowsInvalidFactorCount()
    {
        var factors = ValuationFixtures.AdministrativeMinimum();
        factors.Remove(ValuationFactor.Hazard);

        var exception = Assert.Throws<InvalidFactorCountException>(
            () => JobValuation.Create(JobFamily.Administrative, factors));

        Assert.Equal(14, exception.Expected);
        Assert.Equal(13, exception.Actual);
        Assert.Equal(JobFamily.Administrative, exception.Family);
    }

    [Fact]
    public void PlantWorkshop_WithFourteenFactors_ThrowsInvalidFactorCount()
    {
        var factors = ValuationFixtures.AdministrativeMinimum();

        var exception = Assert.Throws<InvalidFactorCountException>(
            () => JobValuation.Create(JobFamily.PlantWorkshop, factors));

        Assert.Equal(12, exception.Expected);
        Assert.Equal(14, exception.Actual);
    }

    [Fact]
    public void PlantWorkshop_WithTwelveFactorsButSupervisionIncluded_ThrowsUnknownFactor()
    {
        var factors = ValuationFixtures.PlantWorkshopMinimum();
        factors.Remove(ValuationFactor.Hazard);
        factors[ValuationFactor.Supervision] = 17;

        var exception = Assert.Throws<UnknownFactorForFamilyException>(
            () => JobValuation.Create(JobFamily.PlantWorkshop, factors));

        Assert.Equal(ValuationFactor.Supervision, exception.Factor);
    }

    [Fact]
    public void Administrative_WithTwelveFactors_ThrowsInvalidFactorCount()
    {
        var exception = Assert.Throws<InvalidFactorCountException>(
            () => JobValuation.Create(JobFamily.Administrative, ValuationFixtures.PlantWorkshopMinimum()));

        Assert.Equal(14, exception.Expected);
        Assert.Equal(12, exception.Actual);
    }

    [Theory]
    [InlineData(ValuationFactor.Education, 16)]
    [InlineData(ValuationFactor.Education, 126)]
    [InlineData(ValuationFactor.Experience, 24)]
    [InlineData(ValuationFactor.Experience, 126)]
    [InlineData(ValuationFactor.Supervision, 101)]
    [InlineData(ValuationFactor.Hazard, 51)]
    public void Administrative_WithFactorOutOfRange_Throws(ValuationFactor factor, int value)
    {
        var factors = ValuationFixtures.AdministrativeMinimum();
        factors[factor] = value;

        Assert.Throws<FactorScoreOutOfRangeException>(
            () => JobValuation.Create(JobFamily.Administrative, factors));
    }

    [Theory]
    [InlineData(ValuationFactor.Education, 39)]
    [InlineData(ValuationFactor.Education, 121)]
    [InlineData(ValuationFactor.Machinery, 201)]
    [InlineData(ValuationFactor.Hazard, 29)]
    public void PlantWorkshop_WithFactorOutOfRange_Throws(ValuationFactor factor, int value)
    {
        var factors = ValuationFixtures.PlantWorkshopMinimum();
        factors[factor] = value;

        Assert.Throws<FactorScoreOutOfRangeException>(
            () => JobValuation.Create(JobFamily.PlantWorkshop, factors));
    }

    [Fact]
    public void SumOfMinimumFactors_StillExceedsDetailedMinimum_ThresholdOnlyBindsDirectScore()
    {
        // Los mínimos documentados (230 / 290) no son alcanzables hacia abajo con el formulario detallado:
        // la suma de los mínimos de cada factor ya los supera. En el original esa validación se aplica al
        // puntaje directo (puntajevalorado), no a la suma detallada.
        var administrative = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMinimum());
        var plant = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMinimum());

        Assert.True(administrative.TotalScore > administrative.DetailedMinimumScore);
        Assert.True(plant.TotalScore > plant.DetailedMinimumScore);
    }

    [Fact]
    public void ScoreOf_ReturnsFactorValue_AndRejectsForeignFactor()
    {
        var valuation = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMinimum());

        Assert.Equal(66, valuation.ScoreOf(ValuationFactor.Machinery));
        Assert.Throws<UnknownFactorForFamilyException>(() => valuation.ScoreOf(ValuationFactor.Supervision));
    }
}
