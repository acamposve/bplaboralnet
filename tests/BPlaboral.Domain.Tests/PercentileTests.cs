using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// El original llama "percentiles" a una segmentación relativa al máximo observado
/// (app/matriz-resultados/class.crud.php:2498-2535). Estas pruebas fijan ese comportamiento,
/// incluidos los bordes exactos, para que un cambio futuro de criterio sea visible.
/// </summary>
public sealed class PercentileTests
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
    public void OutlierMaximum_ConcentratesMostOfThePopulationInLowestSegment()
    {
        // Con cortes relativos al máximo, un solo paquete atípico desplaza a toda la población:
        // 4 de 5 registros quedan "por debajo del percentil 25". Ese es el efecto que debe validarse
        // con el dueño del producto frente a percentiles estadísticos reales.
        var distribution = Distribution(100m, 100m, 100m, 100m, 1000m);

        Assert.Equal(1000m, distribution.Maximum);
        Assert.Equal(4, distribution.CountIn(AnnualPackageSegment.Below25));
        Assert.Equal(1, distribution.CountIn(AnnualPackageSegment.From75ToMaximum));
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
        Assert.Throws<InvalidPercentileInputException>(() => new AnnualPackageDistribution([]));
    }

    [Fact]
    public void NegativePackage_Throws()
    {
        Assert.Throws<InvalidPercentileInputException>(() => new AnnualPackageDistribution([-1m]));
    }
}
