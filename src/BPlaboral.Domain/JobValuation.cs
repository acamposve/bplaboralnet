namespace BPlaboral.Domain;

/// <summary>
/// Valoración de un cargo: puntajes por factor de una familia concreta y su puntaje total.
/// </summary>
/// <remarks>
/// Regla de suma observada (aritmética simple, sin ponderaciones):
/// app/cargos/assets/js/valoracion-adm.js:424 suma los 14 campos administrativos y
/// app/cargos/assets/js/valoracion-taller.js:392 suma los 12 campos de planta/taller.
/// </remarks>
public sealed class JobValuation
{
    private readonly Dictionary<ValuationFactor, int> _scores;

    private JobValuation(
        JobFamily family,
        ValuationScheme scheme,
        Dictionary<ValuationFactor, int> scores,
        bool creditByLaborExperience)
    {
        Family = family;
        Scheme = scheme;
        _scores = scores;
        CreditByLaborExperience = creditByLaborExperience;
        TotalScore = scores.Values.Sum();
    }

    public JobFamily Family { get; }

    public ValuationScheme Scheme { get; }

    /// <summary>
    /// Marca <c>acreditacion</c> del sistema original (app/cargos/class.crud.php:277-282 y 398-403).
    /// Se activa al elegir el centinela 999 en el factor educación; no altera el puntaje total.
    /// </summary>
    public bool CreditByLaborExperience { get; }

    /// <summary>
    /// Valor que se persiste en la columna <c>acreditacion</c> del original: 1 cuando hay
    /// acreditación por experiencia laboral, 0 en caso contrario.
    /// </summary>
    /// <remarks>
    /// Regla de negocio confirmada: el 999 indica <b>exclusivamente</b> acreditación por experiencia
    /// laboral, se registra como <c>acreditacion = 1</c>, <b>nunca</b> se suma al puntaje y <b>no</b>
    /// modifica el grado ni la banda salarial. Por eso el efecto sobre el puntaje es nulo y el grado
    /// se resuelve con <see cref="TotalScore"/> sin consultar esta marca.
    /// </remarks>
    public int Acreditacion => CreditByLaborExperience ? 1 : 0;

    /// <summary>Suma aritmética de los puntajes de todos los factores de la familia.</summary>
    public int TotalScore { get; }

    public int DetailedMinimumScore => Scheme.DetailedMinimumScore;

    /// <summary>
    /// Indica si el total alcanza el mínimo obligatorio del formato detallado.
    /// Regla de negocio confirmada: 230 administrativo y 290 planta/taller son umbrales obligatorios
    /// que bloquean el guardado; por debajo del mínimo el cargo queda sin grado.
    /// </summary>
    public bool MeetsDetailedMinimumScore => DetailedMinimumPolicy.IsMet(Family, TotalScore);

    public IReadOnlyDictionary<ValuationFactor, int> FactorScores => _scores;

    /// <summary>
    /// Resuelve el grado aplicando el umbral mínimo obligatorio: devuelve <c>null</c> cuando el total
    /// está por debajo del mínimo, aunque la escala cubra ese puntaje.
    /// </summary>
    public string? AssignGrade(GradeScale scale) => DetailedMinimumPolicy.AssignGrade(Family, TotalScore, scale);

    /// <summary>
    /// Puerta de guardado: exige que el puntaje alcance el mínimo obligatorio de la familia.
    /// </summary>
    /// <exception cref="MinimumScoreNotMetException">El total está por debajo del mínimo.</exception>
    public void EnsureSavable() => DetailedMinimumPolicy.EnsureMet(Family, TotalScore);

    /// <summary>
    /// Crea una valoración validando familia, cantidad de factores, pertenencia y rango.
    /// </summary>
    /// <param name="family">Familia del cargo.</param>
    /// <param name="factorScores">Puntaje por factor. Debe contener exactamente los factores de la familia.</param>
    /// <param name="creditByLaborExperience">Marca de acreditación por experiencia laboral (centinela 999).</param>
    /// <exception cref="InvalidFactorCountException">La cantidad de factores no corresponde a la familia.</exception>
    /// <exception cref="UnknownFactorForFamilyException">Se recibió un factor ajeno a la familia.</exception>
    /// <exception cref="SentinelValueNotAllowedException">Se usó el centinela 999 como puntaje.</exception>
    /// <exception cref="FactorScoreOutOfRangeException">Un puntaje está fuera del rango del factor.</exception>
    public static JobValuation Create(
        JobFamily family,
        IReadOnlyDictionary<ValuationFactor, int> factorScores,
        bool creditByLaborExperience = false)
    {
        ArgumentNullException.ThrowIfNull(factorScores);

        var scheme = ValuationScheme.For(family);

        if (factorScores.Count != scheme.FactorCount)
        {
            throw new InvalidFactorCountException(family, scheme.FactorCount, factorScores.Count);
        }

        var validated = new Dictionary<ValuationFactor, int>(scheme.FactorCount);
        foreach (var (factor, value) in factorScores)
        {
            if (!scheme.TryGetRange(factor, out var range))
            {
                throw new UnknownFactorForFamilyException(family, factor);
            }

            if (value == ValuationSentinels.EducationCreditByLaborExperience)
            {
                throw new SentinelValueNotAllowedException(factor, value);
            }

            if (!range.Contains(value))
            {
                throw new FactorScoreOutOfRangeException(factor, value, range.Minimum, range.Maximum);
            }

            validated[factor] = value;
        }

        return new JobValuation(family, scheme, validated, creditByLaborExperience);
    }

    public int ScoreOf(ValuationFactor factor)
    {
        if (!_scores.TryGetValue(factor, out var value))
        {
            throw new UnknownFactorForFamilyException(Family, factor);
        }

        return value;
    }
}
