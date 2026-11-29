namespace BPlaboral.Domain;

/// <summary>
/// Segmento de la distribución de paquete anual tal como lo implementa el sistema original.
/// </summary>
/// <remarks>
/// <b>NOMENCLATURA:</b> el original llama "percentiles" a esta clasificación, pero <b>no</b> calcula
/// cuantiles estadísticos: define cortes como porcentajes del <b>máximo observado</b>
/// (app/matriz-resultados/class.crud.php:2498-2535). Los valores 1, 2, 3, 4 y 99 son los códigos
/// del selector de la pantalla (app/matriz-resultados/percentiles.php:193-223).
/// <para>Decisión de negocio confirmada: se <b>mantiene el cálculo</b> relativo al máximo observado y
/// se corrige la <b>nomenclatura</b> en dominio, API, interfaz y documentación para no confundirlo con
/// percentiles estadísticos reales. Por eso ni el tipo ni el código de esta clase usan la palabra
/// "percentil": hablan de segmentos y de porcentaje relativo al máximo.</para>
/// </remarks>
public enum AnnualPackageSegment
{
    /// <summary>Código 1: desde el 75% del máximo hasta el máximo, ambos inclusive.</summary>
    From75ToMaximum = 1,

    /// <summary>Código 2: desde el 50% del máximo (inclusive) hasta menos del 75%.</summary>
    From50To75 = 2,

    /// <summary>Código 3: desde el 25% del máximo (inclusive) hasta menos del 50%.</summary>
    From25To50 = 3,

    /// <summary>Código 4: menos del 25% del máximo.</summary>
    Below25 = 4,

    /// <summary>Código 99: sin filtro de intervalo (población completa).</summary>
    All = 99
}

/// <summary>
/// Distribución de paquetes anuales y su clasificación por segmentos relativos al máximo.
/// </summary>
/// <remarks>
/// Filtros literales del original (app/matriz-resultados/class.crud.php):
/// <list type="bullet">
/// <item>:2509-2513 código 1 — <c>paqueteanual &gt;= 75%max AND paqueteanual &lt;= max</c></item>
/// <item>:2515-2519 código 2 — <c>paqueteanual &gt;= 50%max AND paqueteanual &lt; 75%max</c></item>
/// <item>:2522-2526 código 3 — <c>paqueteanual &gt;= 25%max AND paqueteanual &lt; 50%max</c></item>
/// <item>:2528-2531 código 4 — <c>paqueteanual &lt; 25%max</c></item>
/// <item>:2532-2535 código 99 — sin filtro</item>
/// </list>
/// El máximo se toma con <c>MAX(paqueteanual)</c> sobre la población filtrada (:2498-2502);
/// si la población está vacía el original no devuelve datos.
/// </remarks>
public sealed class AnnualPackageDistribution
{
    private readonly decimal[] _packages;

    public AnnualPackageDistribution(IEnumerable<decimal> annualPackages)
    {
        ArgumentNullException.ThrowIfNull(annualPackages);

        _packages = [.. annualPackages];

        if (_packages.Length == 0)
        {
            throw new InvalidAnnualPackageDistributionException(
                "La distribución requiere al menos un paquete anual para calcular el máximo de referencia.");
        }

        foreach (var package in _packages)
        {
            if (package < 0m)
            {
                throw new InvalidAnnualPackageDistributionException(
                    $"El paquete anual no puede ser negativo ({package}).");
            }
        }

        Maximum = _packages.Max();
    }

    /// <summary>Máximo paquete anual de la población, usado como referencia de los cortes.</summary>
    public decimal Maximum { get; }

    public IReadOnlyList<decimal> Packages => _packages;

    /// <summary>Umbral del 75% del máximo.</summary>
    public decimal Threshold75 => PercentageOfMaximum(75m);

    /// <summary>Umbral del 50% del máximo.</summary>
    public decimal Threshold50 => PercentageOfMaximum(50m);

    /// <summary>Umbral del 25% del máximo.</summary>
    public decimal Threshold25 => PercentageOfMaximum(25m);

    /// <summary>
    /// Posición de un paquete como porcentaje del máximo observado (62,5 significa «62,5 % del máximo
    /// observado»). Es la magnitud que usa esta clasificación y la que debe mostrarse en la interfaz.
    /// </summary>
    /// <remarks>
    /// No es un percentil estadístico: no representa la posición de un valor dentro de la
    /// distribución ordenada. Si el máximo es 0, se devuelve 0 para no dividir por cero.
    /// </remarks>
    /// <exception cref="InvalidAnnualPackageDistributionException">El paquete anual es negativo.</exception>
    public decimal RelativePercentOfMaximum(decimal annualPackage)
    {
        if (annualPackage < 0m)
        {
            throw new InvalidAnnualPackageDistributionException($"El paquete anual no puede ser negativo ({annualPackage}).");
        }

        return Maximum == 0m ? 0m : annualPackage * 100m / Maximum;
    }

    /// <summary>
    /// Segmento al que pertenece un valor, respetando los bordes del original.
    /// Devuelve <c>null</c> si el valor supera el máximo de la población.
    /// </summary>
    public AnnualPackageSegment? SegmentOf(decimal annualPackage)
    {
        if (annualPackage < 0m)
        {
            throw new InvalidAnnualPackageDistributionException($"El paquete anual no puede ser negativo ({annualPackage}).");
        }

        if (annualPackage > Maximum)
        {
            return null;
        }

        if (annualPackage >= Threshold75)
        {
            return AnnualPackageSegment.From75ToMaximum;
        }

        if (annualPackage >= Threshold50)
        {
            return AnnualPackageSegment.From50To75;
        }

        if (annualPackage >= Threshold25)
        {
            return AnnualPackageSegment.From25To50;
        }

        return AnnualPackageSegment.Below25;
    }

    /// <summary>Paquetes de la población que caen en el segmento indicado.</summary>
    public IReadOnlyList<decimal> ValuesIn(AnnualPackageSegment segment) =>
        [.. _packages.Where(package => IsInSegment(package, segment))];

    /// <summary>Cantidad de paquetes de la población que caen en el segmento indicado.</summary>
    public int CountIn(AnnualPackageSegment segment) => _packages.Count(package => IsInSegment(package, segment));

    /// <summary>
    /// Evalúa la pertenencia a un segmento aplicando exactamente los operadores del original.
    /// </summary>
    public bool IsInSegment(decimal annualPackage, AnnualPackageSegment segment) => segment switch
    {
        AnnualPackageSegment.From75ToMaximum => annualPackage >= Threshold75 && annualPackage <= Maximum,
        AnnualPackageSegment.From50To75 => annualPackage >= Threshold50 && annualPackage < Threshold75,
        AnnualPackageSegment.From25To50 => annualPackage >= Threshold25 && annualPackage < Threshold50,
        AnnualPackageSegment.Below25 => annualPackage < Threshold25,
        AnnualPackageSegment.All => true,
        _ => throw new ArgumentOutOfRangeException(nameof(segment), segment, "Segmento de paquete anual desconocido.")
    };

    private decimal PercentageOfMaximum(decimal percent) => Maximum * percent / 100m;
}
