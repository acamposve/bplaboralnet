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

    /// <summary>
    /// Regla de negocio confirmada: el 999 se registra como <c>acreditacion = 1</c> (y 0 cuando no).
    /// </summary>
    [Fact]
    public void AcreditacionColumn_IsOneWhenCredited_AndZeroOtherwise()
    {
        var factors = ValuationFixtures.AdministrativeMinimum();

        var withoutCredit = JobValuation.Create(JobFamily.Administrative, factors);
        var withCredit = JobValuation.Create(JobFamily.Administrative, factors, creditByLaborExperience: true);

        Assert.Equal(0, withoutCredit.Acreditacion);
        Assert.Equal(1, withCredit.Acreditacion);
    }

    /// <summary>
    /// Regla de negocio confirmada: la acreditación <b>no</b> modifica el grado.
    /// Se compara la misma valoración con y sin acreditación sobre una escala amplia.
    /// </summary>
    [Fact]
    public void CreditByLaborExperience_DoesNotChangeTheGrade()
    {
        var scale = new GradeScale(
            JobFamily.Administrative,
            [
                new GradeRange("I", 200, 249),
                new GradeRange("II", 250, 299),
                new GradeRange("III", 300, 399)
            ]);

        var factors = ValuationFixtures.AdministrativeMinimum();
        var withoutCredit = JobValuation.Create(JobFamily.Administrative, factors);
        var withCredit = JobValuation.Create(JobFamily.Administrative, factors, creditByLaborExperience: true);

        Assert.Equal(withoutCredit.AssignGrade(scale), withCredit.AssignGrade(scale));
        Assert.Equal("I", withCredit.AssignGrade(scale));
    }

    /// <summary>
    /// Regla de negocio confirmada: la acreditación <b>no</b> modifica la banda salarial.
    /// Las bandas son función del grado y de la configuración salarial: no reciben la valoración,
    /// así que la banda resuelta para el grado es la misma con y sin acreditación.
    /// </summary>
    [Fact]
    public void CreditByLaborExperience_DoesNotChangeTheSalaryBand()
    {
        var scale = new GradeScale(JobFamily.Administrative, [new GradeRange("I", 200, 249)]);
        var bands = SalaryBandBuilder.BuildMonthly(
            firstGradeMinimum: 1000m,
            gradeIncreasePercent: 10m,
            stepIncreasePercent: 5m,
            gradeCount: 3);

        var factors = ValuationFixtures.AdministrativeMinimum();
        var withoutCredit = JobValuation.Create(JobFamily.Administrative, factors);
        var withCredit = JobValuation.Create(JobFamily.Administrative, factors, creditByLaborExperience: true);

        var gradeWithoutCredit = withoutCredit.AssignGrade(scale);
        var gradeWithCredit = withCredit.AssignGrade(scale);
        Assert.Equal(gradeWithoutCredit, gradeWithCredit);

        var bandWithoutCredit = bands.Single(band => band.Grade == gradeWithoutCredit);
        var bandWithCredit = bands.Single(band => band.Grade == gradeWithCredit);

        Assert.Equal(bandWithoutCredit, bandWithCredit);
        Assert.Equal(1000m, bandWithCredit.Minimum);
        Assert.Equal(1050m, bandWithCredit.Midpoint);
        Assert.Equal(1102.50m, bandWithCredit.Maximum);
    }

    /// <summary>
    /// Regla de negocio confirmada: la acreditación no altera el puntaje, así que tampoco altera si el
    /// cargo alcanza el mínimo obligatorio ni el resultado de la puerta de guardado.
    /// </summary>
    [Fact]
    public void CreditByLaborExperience_DoesNotAffectTheSaveGate()
    {
        var factors = ValuationFixtures.PlantWorkshopMinimum();
        var withoutCredit = JobValuation.Create(JobFamily.PlantWorkshop, factors);
        var withCredit = JobValuation.Create(JobFamily.PlantWorkshop, factors, creditByLaborExperience: true);

        Assert.Equal(withoutCredit.MeetsDetailedMinimumScore, withCredit.MeetsDetailedMinimumScore);
        Assert.True(withCredit.MeetsDetailedMinimumScore);

        withoutCredit.EnsureSavable();
        withCredit.EnsureSavable();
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
