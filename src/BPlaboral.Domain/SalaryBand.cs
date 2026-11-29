namespace BPlaboral.Domain;

/// <summary>
/// Banda salarial de un grado: mínimo, punto medio y máximo.
/// </summary>
/// <remarks>
/// La construcción de los tres niveles está en app/matriz-resultados/class.crud.php:136-138:
/// <c>minimo = round(ingreso_minimo,2)</c>, <c>medio = round(minimo + minimo*incremento,2)</c>,
/// <c>maximo = round(medio + medio*incremento,2)</c>.
/// La pertenencia de un salario a la banda es una decisión de diseño de esta reimplementación:
/// se usan ambos extremos inclusivos, por coherencia con el intervalo inclusivo que el original
/// usa para asignar grados (app/cargos/class.crud.php:1311-1312).
/// </remarks>
public sealed record SalaryBand
{
    public SalaryBand(string grade, decimal minimum, decimal midpoint, decimal maximum)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(grade);

        if (minimum < 0m)
        {
            throw new InvalidSalaryBandException($"El mínimo de la banda {grade} no puede ser negativo ({minimum}).");
        }

        if (minimum > midpoint)
        {
            throw new InvalidSalaryBandException(
                $"En la banda {grade} el mínimo ({minimum}) supera el punto medio ({midpoint}).");
        }

        if (midpoint > maximum)
        {
            throw new InvalidSalaryBandException(
                $"En la banda {grade} el punto medio ({midpoint}) supera el máximo ({maximum}).");
        }

        Grade = grade;
        Minimum = minimum;
        Midpoint = midpoint;
        Maximum = maximum;
    }

    public string Grade { get; }

    public decimal Minimum { get; }

    public decimal Midpoint { get; }

    public decimal Maximum { get; }

    /// <summary>Amplitud total de la banda (máximo menos mínimo).</summary>
    public decimal Width => Maximum - Minimum;

    /// <summary>
    /// Indica si el salario cae dentro de la banda, incluidos ambos extremos exactos.
    /// </summary>
    public bool Contains(decimal salary) => salary >= Minimum && salary <= Maximum;

    /// <summary>
    /// Diferencia entre el salario real y el límite indicado, redondeada a dos decimales
    /// como en el original (<c>ROUND(real - banda, 2)</c>, app/matriz-resultados/class.crud.php).
    /// Positivo significa por encima del límite.
    /// </summary>
    public decimal DifferenceFrom(BandLimit limit, decimal salary) =>
        Math.Round(salary - ValueOf(limit), 2, MidpointRounding.AwayFromZero);

    public decimal ValueOf(BandLimit limit) => limit switch
    {
        BandLimit.Minimum => Minimum,
        BandLimit.Midpoint => Midpoint,
        BandLimit.Maximum => Maximum,
        _ => throw new ArgumentOutOfRangeException(nameof(limit), limit, "Límite de banda desconocido.")
    };
}

/// <summary>Niveles de referencia de una banda salarial.</summary>
public enum BandLimit
{
    Minimum,
    Midpoint,
    Maximum
}
