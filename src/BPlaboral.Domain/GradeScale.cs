namespace BPlaboral.Domain;

/// <summary>
/// Intervalo de puntaje asociado a un grado de la escala empresarial.
/// </summary>
/// <remarks>
/// El original asigna el grado con un intervalo inclusivo por ambos extremos:
/// <c>minimo &lt;= puntaje AND maximo &gt;= puntaje</c>
/// (app/cargos/class.crud.php:1311-1312 para administrativos y :1330-1331 para planta/taller).
/// </remarks>
public sealed record GradeRange
{
    public GradeRange(string grade, int minimum, int maximum)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(grade);

        if (minimum > maximum)
        {
            throw new ArgumentOutOfRangeException(nameof(minimum), minimum, $"El grado {grade} tiene mínimo mayor que máximo ({maximum}).");
        }

        Grade = grade;
        Minimum = minimum;
        Maximum = maximum;
    }

    public string Grade { get; }

    public int Minimum { get; }

    public int Maximum { get; }

    public bool Contains(int score) => score >= Minimum && score <= Maximum;
}

/// <summary>
/// Escala empresarial de grados de una familia (tabla <c>tipo_escala_empresarial</c>).
/// El número de grados es configuración de la empresa: no se fija en código.
/// </summary>
public sealed class GradeScale
{
    public GradeScale(JobFamily family, IEnumerable<GradeRange> ranges)
    {
        ArgumentNullException.ThrowIfNull(ranges);

        Family = family;
        Ranges = [.. ranges];

        if (Ranges.Count == 0)
        {
            throw new ArgumentException("La escala debe tener al menos un grado.", nameof(ranges));
        }

        var labels = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var range in Ranges)
        {
            if (!labels.Add(range.Grade))
            {
                throw new ArgumentException($"El grado '{range.Grade}' está repetido en la escala.", nameof(ranges));
            }
        }
    }

    public JobFamily Family { get; }

    public IReadOnlyList<GradeRange> Ranges { get; }

    /// <summary>
    /// Devuelve el primer grado que contiene el puntaje, o <c>null</c> si ninguno lo contiene.
    /// El original deja el grado vacío en ese caso (app/cargos/assets/js/valoracion-adm.js:858-867).
    /// </summary>
    public string? AssignGrade(int score)
    {
        foreach (var range in Ranges)
        {
            if (range.Contains(score))
            {
                return range.Grade;
            }
        }

        return null;
    }
}
