namespace BPlaboral.Domain;

/// <summary>
/// Esquema de valoración de una familia de cargo: qué factores intervienen, qué rango admite cada uno
/// y cuál es el puntaje mínimo esperado para el formato detallado.
/// </summary>
/// <remarks>
/// Los rangos provienen de la validación <c>checkRangos()</c> del JavaScript original.
/// <para>Administrativos (app/cargos/assets/js/valoracion-adm.js:445-808):
/// educacion 17-125 (:449), experiencia 25-125 (:477), problemas 37-150 (:502),
/// supervision 17-100 (:528), financiera 15-60 (:554), maquinarias 17-50 (:579),
/// contactos 10-40 (:604), decisiones 20-80 (:630), informacion 17-70 (:655),
/// esfuerzo 10-30 (:680), mental 15-60 (:706), sensorial 7-30 (:732),
/// ambiental 10-30 (:758), riesgo 17-50 (:783).</para>
/// <para>Planta/taller (app/cargos/assets/js/valoracion-taller.js:414-712):
/// educacion 40-120 (:416), experiencia 24-120 (:444), problemas 46-140 (:469),
/// maquinarias 66-200 (:496), contactos 17-50 (:521), decisiones 6-20 (:546),
/// informacion 6-20 (:570), esfuerzo 20-60 (:596), mental 12-60 (:621),
/// sensorial 12-60 (:646), ambiental 20-60 (:671), riesgo 30-90 (:696).</para>
/// <para>Mínimos del formato detallado (230 administrativo / 290 planta-taller):
/// textos de app/cargos/valoracion-adm.php:135-137 y valoracion-taller.php:108-110;
/// validación en app/cargos/assets/js/valoracion-adm.js:858 y valoracion-taller.js:755.</para>
/// </remarks>
public sealed class ValuationScheme
{
    private readonly Dictionary<ValuationFactor, FactorRange> _ranges;

    private ValuationScheme(JobFamily family, int detailedMinimumScore, IEnumerable<FactorRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        Family = family;
        DetailedMinimumScore = detailedMinimumScore;

        var ordered = new List<FactorRange>();
        _ranges = new Dictionary<ValuationFactor, FactorRange>();
        foreach (var range in ranges)
        {
            if (!_ranges.TryAdd(range.Factor, range))
            {
                throw new ArgumentException($"El factor {range.Factor} está repetido en el esquema {family}.", nameof(ranges));
            }

            ordered.Add(range);
        }

        Factors = ordered;
    }

    /// <summary>Administrativos: 14 factores, mínimo detallado 230.</summary>
    public static ValuationScheme Administrative { get; } = new(
        JobFamily.Administrative,
        230,
        [
            new(ValuationFactor.Education, 17, 125),
            new(ValuationFactor.Experience, 25, 125),
            new(ValuationFactor.ProblemSolving, 37, 150),
            new(ValuationFactor.Supervision, 17, 100),
            new(ValuationFactor.FinancialResponsibility, 15, 60),
            new(ValuationFactor.Machinery, 17, 50),
            new(ValuationFactor.Contacts, 10, 40),
            new(ValuationFactor.DecisionMaking, 20, 80),
            new(ValuationFactor.Information, 17, 70),
            new(ValuationFactor.PhysicalEffort, 10, 30),
            new(ValuationFactor.MentalDemand, 15, 60),
            new(ValuationFactor.SensoryDemand, 7, 30),
            new(ValuationFactor.EnvironmentalConditions, 10, 30),
            new(ValuationFactor.Hazard, 17, 50)
        ]);

    /// <summary>Planta/taller: 12 factores, mínimo detallado 290.</summary>
    public static ValuationScheme PlantWorkshop { get; } = new(
        JobFamily.PlantWorkshop,
        290,
        [
            new(ValuationFactor.Education, 40, 120),
            new(ValuationFactor.Experience, 24, 120),
            new(ValuationFactor.ProblemSolving, 46, 140),
            new(ValuationFactor.Machinery, 66, 200),
            new(ValuationFactor.Contacts, 17, 50),
            new(ValuationFactor.DecisionMaking, 6, 20),
            new(ValuationFactor.Information, 6, 20),
            new(ValuationFactor.PhysicalEffort, 20, 60),
            new(ValuationFactor.MentalDemand, 12, 60),
            new(ValuationFactor.SensoryDemand, 12, 60),
            new(ValuationFactor.EnvironmentalConditions, 20, 60),
            new(ValuationFactor.Hazard, 30, 90)
        ]);

    public JobFamily Family { get; }

    /// <summary>Número de factores que exige la familia (14 administrativo, 12 planta/taller).</summary>
    public int FactorCount => Factors.Count;

    /// <summary>Puntaje mínimo del formato detallado (230 / 290). Es una referencia de interfaz, no un bloqueo.</summary>
    public int DetailedMinimumScore { get; }

    public IReadOnlyList<FactorRange> Factors { get; }

    public static ValuationScheme For(JobFamily family) => family switch
    {
        JobFamily.Administrative => Administrative,
        JobFamily.PlantWorkshop => PlantWorkshop,
        _ => throw new ArgumentOutOfRangeException(nameof(family), family, "Familia de cargo desconocida.")
    };

    public bool TryGetRange(ValuationFactor factor, out FactorRange range) => _ranges.TryGetValue(factor, out range);

    public FactorRange RangeOf(ValuationFactor factor)
    {
        if (!_ranges.TryGetValue(factor, out var range))
        {
            throw new UnknownFactorForFamilyException(Family, factor);
        }

        return range;
    }
}
