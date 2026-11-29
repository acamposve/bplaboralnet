using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Clasificación de paquetes anuales por <b>porcentaje del máximo observado</b>
/// (app/matriz-resultados/class.crud.php:2498-2535).
/// </summary>
/// <remarks>
/// El sistema original llamaba "percentiles" a esta segmentación, pero no calcula cuantiles
/// estadísticos. Decisión de negocio confirmada: se mantiene el cálculo y se corrige la
/// nomenclatura. Estas pruebas fijan el comportamiento y los bordes exactos para que cualquier
/// cambio de criterio sea visible, y comprueban explícitamente que la referencia es el máximo
/// observado y no la posición en la distribución ordenada.
/// </remarks>
public sealed class AnnualPackageDistributionTests
{
    private static AnnualPackageDistribution Distribution(params decimal[] packages) => new(packages);

    [Fact]
    public void OneElement_MaximumIsThatElement_AndItFallsInFirstSegment()
    {
        var distribution = Distribution(1000m);

        Assert.Equal(1000m, distribution.Maximum);
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
        Assert.Equal(0, distribution.CountIn(AnnualPackageSegment.From50To75));
        Assert.Equal(0, distribution.CountIn(AnnualPackageSegment.From25To50));
        Assert.Equal(0, distribution.CountIn(AnnualPackageSegment.Below25));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.All));
    }

    [Fact]
    public void TwoElements_ClassifyAgainstFiftyPercentBoundary()
    {
        var distribution = Distribution(500m, 1000m);

        Assert.Equal(1000m, distribution.Maximum);
        Assert.Equal(750m, distribution.Threshold75);
        Assert.Equal(500m, distribution.Threshold50);
        Assert.Equal(250m, distribution.Threshold25);

        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From50To75));
        Assert.Equal(0, distribution.CountIn(AnnualPackageSegment.Below25));
        Assert.Single(distribution.ValuesIn(AnnualPackageSegment.From50To75));
    }

    [Fact]
    public void FourElements_ClassifyAgainstRelativeThresholds()
    {
        var distribution = Distribution(400m, 800m, 1200m, 1600m);

        Assert.Equal(1600m, distribution.Maximum);
        Assert.Equal(1200m, distribution.Threshold75);
        Assert.Equal(800m, distribution.Threshold50);
        Assert.Equal(400m, distribution.Threshold25);

        Assert.Equal(2, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From50To75));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From25To50));
        Assert.Equal(0, distribution.CountIn(AnnualPackageSegment.Below25));
    }

    [Fact]
    public void ElevenElements_CountsPartitionTheWholePopulation()
    {
        var distribution = Distribution(
            100m, 200m, 300m, 400m, 500m, 600m, 700m, 800m, 900m, 1000m, 1100m);

        Assert.Equal(1100m, distribution.Maximum);
        Assert.Equal(825m, distribution.Threshold75);
        Assert.Equal(550m, distribution.Threshold50);
        Assert.Equal(275m, distribution.Threshold25);

        Assert.Equal(3, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
        Assert.Equal(3, distribution.CountIn(AnnualPackageSegment.From50To75));
        Assert.Equal(3, distribution.CountIn(AnnualPackageSegment.From25To50));
        Assert.Equal(2, distribution.CountIn(AnnualPackageSegment.Below25));
        Assert.Equal(11, distribution.CountIn(AnnualPackageSegment.All));
    }

    [Fact]
    public void EarlierBucketsExcludeTheirUpperBound_ButIncludeTheirLowerBound()
    {
        var distribution = Distribution(1000m);

        // Cota inferior inclusiva del primer segmento.
        Assert.Equal(AnnualPackageSegment.From75ToMaximum, distribution.SegmentOf(750m));
        // Cota superior exclusiva del segundo segmento: 749.99 cae en el segundo tramo.
        Assert.Equal(AnnualPackageSegment.From50To75, distribution.SegmentOf(749.99m));
        // Cota inferior inclusiva del segundo segmento.
        Assert.Equal(AnnualPackageSegment.From50To75, distribution.SegmentOf(500m));
        Assert.Equal(AnnualPackageSegment.From25To50, distribution.SegmentOf(499.99m));
        // Cota inferior inclusiva del tercer segmento.
        Assert.Equal(AnnualPackageSegment.From25To50, distribution.SegmentOf(250m));
        Assert.Equal(AnnualPackageSegment.Below25, distribution.SegmentOf(249.99m));
        // El máximo pertenece al primer segmento, con cota superior inclusiva.
        Assert.Equal(AnnualPackageSegment.From75ToMaximum, distribution.SegmentOf(1000m));
    }

    [Fact]
    public void SegmentOf_ValueAboveMaximum_ReturnsNull()
    {
        var distribution = Distribution(500m, 1000m);

        Assert.Null(distribution.SegmentOf(1000.01m));
    }

    [Fact]
    public void ReferenceIsObservedMaximum_NotPositionInTheSortedDistribution()
    {
        // Distingue esta clasificación de un percentil estadístico real. Con 5 elementos, el valor
        // central (100) ocupa la mediana de la muestra; sin embargo, como 100 es el 10 % del máximo
        // observado (1000), cae en el segmento más bajo. Un percentil estadístico lo situaría en el 50.
        var distribution = Distribution(100m, 100m, 100m, 100m, 1000m);

        Assert.Equal(1000m, distribution.Maximum);
        Assert.Equal(10m, distribution.RelativePercentOfMaximum(100m));
        Assert.Equal(AnnualPackageSegment.Below25, distribution.SegmentOf(100m));
        Assert.Equal(4, distribution.CountIn(AnnualPackageSegment.Below25));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
    }

    [Theory]
    [InlineData(0, 0)]
    [InlineData(250, 25)]
    [InlineData(500, 50)]
    [InlineData(750, 75)]
    [InlineData(1000, 100)]
    public void RelativePercentOfMaximum_IsPercentageOfTheObservedMaximum(decimal package, decimal expectedPercent)
    {
        var distribution = Distribution(1000m);

        Assert.Equal(expectedPercent, distribution.RelativePercentOfMaximum(package));
    }

    [Fact]
    public void RelativePercentOfMaximum_WithZeroMaximum_ReturnsZero()
    {
        var distribution = Distribution(0m);

        Assert.Equal(0m, distribution.RelativePercentOfMaximum(0m));

        // Borde heredado del original: si el máximo observado es 0, el umbral del 75 % también es 0,
        // así que 0 >= 0 y el valor cae en el segmento más alto (código 1). No se "mejora" el
        // comportamiento sin decisión del dueño; se fija aquí para que el cambio sea visible.
        Assert.Equal(AnnualPackageSegment.From75ToMaximum, distribution.SegmentOf(0m));
    }

    [Fact]
    public void ValueEqualToZero_IsClassifiedInLowestSegment()
    {
        var distribution = Distribution(0m, 1000m);

        Assert.Equal(AnnualPackageSegment.Below25, distribution.SegmentOf(0m));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.Below25));
    }

    [Fact]
    public void EmptyPopulation_Throws()
    {
        Assert.Throws<InvalidAnnualPackageDistributionException>(() => new AnnualPackageDistribution([]));
    }

    [Fact]
    public void NegativePackage_Throws()
    {
        Assert.Throws<InvalidAnnualPackageDistributionException>(() => new AnnualPackageDistribution([-1m]));
    }

    [Fact]
    public void NegativePackageInRelativePercent_Throws()
    {
        var distribution = Distribution(1000m);

        Assert.Throws<InvalidAnnualPackageDistributionException>(
            () => distribution.RelativePercentOfMaximum(-1m));
    }
}
