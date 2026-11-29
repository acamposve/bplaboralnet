using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Pruebas del centinela 999. Según el código PHP original (app/cargos/valoracion-taller.php:386-388,
/// app/cargos/assets/js/valoracion-adm.js:161-165 y app/cargos/class.crud.php:277-282 y 398-403),
/// el 999 no es un puntaje: selecciona el modo "acreditación por experiencia laboral", pone el campo
/// educacion en 0 y hace editable su captura manual.
/// </summary>
public sealed class Sentinel999Tests
{
    [Fact]
    public void SentinelValue_Is999()
    {
        Assert.Equal(999, ValuationSentinels.EducationCreditByLaborExperience);
    }

    [Fact]
    public void UsingSentinelAsFactorScore_ThrowsExplicitSentinelException()
    {
        var factors = ValuationFixtures.AdministrativeMinimum();
        factors[ValuationFactor.Education] = ValuationSentinels.EducationCreditByLaborExperience;

        var exception = Assert.Throws<SentinelValueNotAllowedException>(
            () => JobValuation.Create(JobFamily.Administrative, factors));

        Assert.Equal(ValuationFactor.Education, exception.Factor);
        Assert.Equal(999, exception.Sentinel);
    }

    [Fact]
    public void UsingSentinelInPlantWorkshop_AlsoThrowsExplicitSentinelException()
    {
        var factors = ValuationFixtures.PlantWorkshopMinimum();
        factors[ValuationFactor.Education] = ValuationSentinels.EducationCreditByLaborExperience;

        Assert.Throws<SentinelValueNotAllowedException>(
            () => JobValuation.Create(JobFamily.PlantWorkshop, factors));
    }

    [Fact]
    public void SentinelDoesNotLeakIntoTotalScore_FlagCarriesTheMeaningInstead()
    {
        var factors = ValuationFixtures.AdministrativeMinimum();
        var withoutCredit = JobValuation.Create(JobFamily.Administrative, factors);
        var withCredit = JobValuation.Create(JobFamily.Administrative, factors, creditByLaborExperience: true);

        Assert.False(withoutCredit.CreditByLaborExperience);
        Assert.True(withCredit.CreditByLaborExperience);
        Assert.Equal(withoutCredit.TotalScore, withCredit.TotalScore);
        Assert.Equal(234, withCredit.TotalScore);
    }

    [Fact]
    public void EducationScoreZero_IsRejectedByRange_AsInTheOriginalForm()
    {
        // El JavaScript deja educacion en 0 tras elegir 999 y solo habilita el guardado cuando el usuario
        // digita un valor; el campo nunca se persiste en 0 (valoracion-adm.js:824-831).
        var factors = ValuationFixtures.AdministrativeMinimum();
        factors[ValuationFactor.Education] = 0;

        Assert.Throws<FactorScoreOutOfRangeException>(
            () => JobValuation.Create(JobFamily.Administrative, factors));
    }
}
