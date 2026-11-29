using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Umbrales mínimos obligatorios del formato detallado: 230 administrativo y 290 planta/taller.
/// </summary>
/// <remarks>
/// Regla de negocio confirmada: son <b>obligatorios</b>, <b>bloquean el guardado</b> cuando no se
/// cumplen, y por debajo del mínimo el cargo <b>queda sin grado asignado</b>.
/// <para>Estas pruebas fijan los bordes exactos (mínimo − 1, mínimo, mínimo + 1), el bloqueo de
/// guardado, la supresión del grado y la coherencia del catálogo de factores frente al umbral.</para>
/// </remarks>
public sealed class MinimumScoreTests
{
    /// <summary>Escala deliberadamente amplia: cubre puntajes por debajo del umbral.</summary>
    private static GradeScale WideScale(JobFamily family) => new(
        family,
        [
            new GradeRange("I", 200, 249),
            new GradeRange("II", 250, 299),
            new GradeRange("III", 300, 399)
        ]);

    [Fact]
    public void Minimums_Are230Administrative_And290PlantWorkshop()
    {
        Assert.Equal(230, DetailedMinimumPolicy.MinimumScoreFor(JobFamily.Administrative));
        Assert.Equal(290, DetailedMinimumPolicy.MinimumScoreFor(JobFamily.PlantWorkshop));

        Assert.Equal(230, ValuationScheme.Administrative.DetailedMinimumScore);
        Assert.Equal(290, ValuationScheme.PlantWorkshop.DetailedMinimumScore);
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(229, false)]
    [InlineData(230, true)]
    [InlineData(231, true)]
    public void AdministrativeMinimum_BorderIsInclusive(int score, bool expected)
    {
        Assert.Equal(expected, DetailedMinimumPolicy.IsMet(JobFamily.Administrative, score));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(289, false)]
    [InlineData(290, true)]
    [InlineData(291, true)]
    public void PlantWorkshopMinimum_BorderIsInclusive(int score, bool expected)
    {
        Assert.Equal(expected, DetailedMinimumPolicy.IsMet(JobFamily.PlantWorkshop, score));
    }

    [Fact]
    public void EnsureMet_ThrowsBelowAdministrativeMinimum()
    {
        var exception = Assert.Throws<MinimumScoreNotMetException>(
            () => DetailedMinimumPolicy.EnsureMet(JobFamily.Administrative, 229));

        Assert.Equal(JobFamily.Administrative, exception.Family);
        Assert.Equal(230, exception.Minimum);
        Assert.Equal(229, exception.Actual);
        Assert.Contains("230", exception.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void EnsureMet_ThrowsBelowPlantWorkshopMinimum()
    {
        var exception = Assert.Throws<MinimumScoreNotMetException>(
            () => DetailedMinimumPolicy.EnsureMet(JobFamily.PlantWorkshop, 289));

        Assert.Equal(290, exception.Minimum);
        Assert.Equal(289, exception.Actual);
    }

    [Fact]
    public void EnsureMet_DoesNotThrowAtTheMinimum()
    {
        DetailedMinimumPolicy.EnsureMet(JobFamily.Administrative, 230);
        DetailedMinimumPolicy.EnsureMet(JobFamily.PlantWorkshop, 290);
    }

    [Fact]
    public void EnsureMet_DoesNotThrowAboveTheMinimum()
    {
        DetailedMinimumPolicy.EnsureMet(JobFamily.Administrative, 231);
        DetailedMinimumPolicy.EnsureMet(JobFamily.PlantWorkshop, 291);
    }

    [Fact]
    public void AssignGrade_ReturnsNullBelowTheMinimum_EvenWhenTheScaleCoversTheScore()
    {
        var scale = WideScale(JobFamily.Administrative);

        // La banda I cubre 200..249, pero el umbral obligatorio es 230.
        Assert.Equal("I", scale.AssignGrade(220));
        Assert.Null(DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 220, scale));
        Assert.Null(DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 229, scale));
    }

    [Fact]
    public void AssignGrade_ReturnsTheGradeFromTheMinimumUpwards()
    {
        var scale = WideScale(JobFamily.Administrative);

        Assert.Equal("I", DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 230, scale));
        Assert.Equal("I", DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 249, scale));
        Assert.Equal("II", DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 250, scale));
    }

    [Fact]
    public void AssignGrade_ReturnsNullBelowPlantWorkshopMinimum()
    {
        var scale = WideScale(JobFamily.PlantWorkshop);

        Assert.Null(DetailedMinimumPolicy.AssignGrade(JobFamily.PlantWorkshop, 289, scale));
        Assert.Equal("II", DetailedMinimumPolicy.AssignGrade(JobFamily.PlantWorkshop, 290, scale));
    }

    [Fact]
    public void AssignGrade_ReturnsNullWhenNoBandCoversTheScore_EvenAboveTheMinimum()
    {
        var narrowScale = new GradeScale(JobFamily.Administrative, [new GradeRange("I", 230, 240)]);

        Assert.Null(DetailedMinimumPolicy.AssignGrade(JobFamily.Administrative, 300, narrowScale));
    }

    [Fact]
    public void ValuationAtFactorMinimums_IsSavable()
    {
        var valuation = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMinimum());

        Assert.Equal(234, valuation.TotalScore);
        Assert.True(valuation.MeetsDetailedMinimumScore);
        valuation.EnsureSavable();
    }

    [Fact]
    public void PlantWorkshopValuationAtFactorMinimums_IsSavable()
    {
        var valuation = JobValuation.Create(JobFamily.PlantWorkshop, ValuationFixtures.PlantWorkshopMinimum());

        Assert.Equal(299, valuation.TotalScore);
        Assert.True(valuation.MeetsDetailedMinimumScore);
        valuation.EnsureSavable();
    }

    [Fact]
    public void ValuationAssignGrade_UsesTheSameMinimumGate()
    {
        var valuation = JobValuation.Create(JobFamily.Administrative, ValuationFixtures.AdministrativeMinimum());
        var scale = WideScale(JobFamily.Administrative);

        // 234 alcanza el mínimo (230) y cae en la banda I (200..249).
        Assert.Equal("I", valuation.AssignGrade(scale));
    }

    /// <summary>
    /// Control de coherencia del catálogo: con los rangos vigentes, el puntaje más bajo alcanzable
    /// (suma de los mínimos de cada factor) no puede quedar por debajo del umbral obligatorio.
    /// Si alguien relaja un rango y rompe el umbral, esta prueba falla de inmediato.
    /// </summary>
    [Theory]
    [InlineData(JobFamily.Administrative, 234)]
    [InlineData(JobFamily.PlantWorkshop, 299)]
    public void LowestReachableScore_IsNotBelowTheMandatoryMinimum(JobFamily family, int expectedLowest)
    {
        var lowest = DetailedMinimumPolicy.LowestReachableScore(family);

        Assert.Equal(expectedLowest, lowest);
        Assert.True(
            lowest >= DetailedMinimumPolicy.MinimumScoreFor(family),
            $"El catálogo de factores permite un puntaje ({lowest}) inferior al mínimo obligatorio " +
            $"({DetailedMinimumPolicy.MinimumScoreFor(family)}) para {family}.");
    }
}
