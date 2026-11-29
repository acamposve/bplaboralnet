namespace BPlaboral.Domain;

/// <summary>
/// Construye bandas salariales con la progresión observada en el sistema PHP original.
/// </summary>
/// <remarks>
/// <para>Progresión mensual (app/matriz-resultados/class.crud.php:136-138 y :153-155):
/// el primer grado arranca en <c>sueldomin</c>; cada grado siguiente multiplica el mínimo por
/// <c>(1 + porcentaje_grados/100)</c>; dentro del grado, medio y máximo se calculan en cascada con
/// <c>(1 + porcentaje_pasos/100)</c> sobre el nivel anterior.</para>
/// <para>Redondeo: el original usa <c>round(x, 2)</c> de PHP, que redondea la mitad hacia fuera de cero.
/// Aquí se replica con <see cref="MidpointRounding.AwayFromZero"/>.</para>
/// <para><b>HIPÓTESIS A VALIDAR (defecto preservado):</b> el punto medio anual del primer grado se calcula
/// en el original sobre el mínimo <b>mensual</b> y el máximo anual sobre el medio <b>mensual</b>
/// (app/matriz-resultados/class.crud.php:147-148):
/// <c>$medio_anual = round($minimo_anual + ($minimo * $incremento...));</c>
/// <c>$maximo_anual = round($medio_anual + ($medio * $incremento...));</c>.
/// La documentación de análisis lo marca como defecto potencial y advierte de no corregirlo por suposición,
/// por lo que <see cref="BuildAnnualPreservingLegacyBase"/> reproduce ese cálculo tal cual.</para>
/// </remarks>
public static class SalaryBandBuilder
{
    /// <summary>Redondeo monetario del original: <c>round($valor, 2)</c> de PHP.</summary>
    public const MidpointRounding MonetaryRounding = MidpointRounding.AwayFromZero;

    /// <summary>
    /// Construye las bandas mensuales para <paramref name="gradeCount"/> grados.
    /// </summary>
    /// <param name="firstGradeMinimum">Ingreso mínimo del grado I (<c>sueldomin</c>).</param>
    /// <param name="gradeIncreasePercent">Incremento entre grados en porcentaje (<c>porcentaje_grados</c>).</param>
    /// <param name="stepIncreasePercent">Incremento entre mínimo, medio y máximo (<c>porcentaje_pasos</c>).</param>
    /// <param name="gradeCount">Número de grados configurados en la escala.</param>
    public static IReadOnlyList<SalaryBand> BuildMonthly(
        decimal firstGradeMinimum,
        decimal gradeIncreasePercent,
        decimal stepIncreasePercent,
        int gradeCount)
    {
        ValidateInputs(firstGradeMinimum, gradeIncreasePercent, stepIncreasePercent, gradeCount);

        var gradeFactor = gradeIncreasePercent / 100m;
        var stepFactor = stepIncreasePercent / 100m;

        var bands = new List<SalaryBand>(gradeCount);
        var minimum = Round(firstGradeMinimum);

        for (var index = 1; index <= gradeCount; index++)
        {
            if (index > 1)
            {
                minimum = Round(minimum + (minimum * gradeFactor));
            }

            var midpoint = Round(minimum + (minimum * stepFactor));
            var maximum = Round(midpoint + (midpoint * stepFactor));

            bands.Add(new SalaryBand(GradeLabel(index), minimum, midpoint, maximum));
        }

        return bands;
    }

    /// <summary>
    /// Construye las bandas anuales replicando el cálculo anual del original, incluida la mezcla de bases
    /// mensuales en el primer grado (ver la advertencia de la clase).
    /// </summary>
    /// <param name="monthlyBands">Bandas mensuales ya calculadas; se usan sus dos primeros valores como base.</param>
    /// <param name="firstGradeMinimumAnnual">Mínimo anual del grado I (<c>sueldomin_anual</c>).</param>
    /// <param name="gradeIncreasePercentAnnual">Incremento anual entre grados.</param>
    /// <param name="stepIncreasePercentAnnual">Incremento anual entre mínimo, medio y máximo.</param>
    public static IReadOnlyList<SalaryBand> BuildAnnualPreservingLegacyBase(
        IReadOnlyList<SalaryBand> monthlyBands,
        decimal firstGradeMinimumAnnual,
        decimal gradeIncreasePercentAnnual,
        decimal stepIncreasePercentAnnual)
    {
        ArgumentNullException.ThrowIfNull(monthlyBands);

        if (monthlyBands.Count == 0)
        {
            throw new ArgumentException("Se requieren bandas mensuales para construir las anuales.", nameof(monthlyBands));
        }

        ValidateInputs(firstGradeMinimumAnnual, gradeIncreasePercentAnnual, stepIncreasePercentAnnual, monthlyBands.Count);

        var gradeFactor = gradeIncreasePercentAnnual / 100m;
        var stepFactor = stepIncreasePercentAnnual / 100m;

        var firstMonthlyBand = monthlyBands[0];
        var monthlyMinimum = firstMonthlyBand.Minimum;
        var monthlyMidpoint = firstMonthlyBand.Midpoint;

        var bands = new List<SalaryBand>(monthlyBands.Count);
        var minimum = Round(firstGradeMinimumAnnual);

        for (var index = 1; index <= monthlyBands.Count; index++)
        {
            decimal midpoint;
            decimal maximum;

            if (index == 1)
            {
                midpoint = Round(minimum + (monthlyMinimum * stepFactor));
                maximum = Round(midpoint + (monthlyMidpoint * stepFactor));
            }
            else
            {
                minimum = Round(minimum + (minimum * gradeFactor));
                midpoint = Round(minimum + (minimum * stepFactor));
                maximum = Round(midpoint + (midpoint * stepFactor));
            }

            bands.Add(new SalaryBand(GradeLabel(index), minimum, midpoint, maximum));
        }

        return bands;
    }

    /// <summary>Etiqueta romana del grado, con el mismo estilo I, II, III... que usa el original.</summary>
    public static string GradeLabel(int gradeNumber)
    {
        if (gradeNumber < 1 || gradeNumber > 30)
        {
            throw new ArgumentOutOfRangeException(nameof(gradeNumber), gradeNumber, "El grado debe estar entre 1 y 30.");
        }

        return ToRoman(gradeNumber);
    }

    private static decimal Round(decimal value) => Math.Round(value, 2, MonetaryRounding);

    private static void ValidateInputs(decimal minimum, decimal gradePercent, decimal stepPercent, int gradeCount)
    {
        if (minimum < 0m)
        {
            throw new InvalidSalaryBandException($"El ingreso mínimo no puede ser negativo ({minimum}).");
        }

        if (gradePercent < 0m)
        {
            throw new InvalidSalaryBandException($"El incremento entre grados no puede ser negativo ({gradePercent}).");
        }

        if (stepPercent < 0m)
        {
            throw new InvalidSalaryBandException($"El incremento entre pasos no puede ser negativo ({stepPercent}).");
        }

        if (gradeCount < 1)
        {
            throw new InvalidSalaryBandException($"La escala debe tener al menos un grado ({gradeCount}).");
        }
    }

    private static readonly (int Value, string Symbol)[] RomanTable =
    [
        (10, "X"), (9, "IX"), (5, "V"), (4, "IV"), (1, "I")
    ];

    private static string ToRoman(int number)
    {
        var result = new System.Text.StringBuilder();
        var remaining = number;

        foreach (var (value, symbol) in RomanTable)
        {
            while (remaining >= value)
            {
                result.Append(symbol);
                remaining -= value;
            }

            if (remaining == 0)
            {
                break;
            }
        }

        return result.ToString();
    }
}
