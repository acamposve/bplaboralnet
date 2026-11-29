namespace BPlaboral.Domain;

/// <summary>
/// Umbrales mínimos de puntaje del formato detallado y su efecto sobre el guardado y el grado.
/// </summary>
/// <remarks>
/// <para>Regla de negocio confirmada por el dueño del producto:</para>
/// <list type="bullet">
/// <item>230 es el <b>mínimo administrativo</b>.</item>
/// <item>290 es el <b>mínimo de planta/taller</b>.</item>
/// <item>Son umbrales <b>obligatorios</b> y <b>bloquean el guardado</b> si no se cumplen.</item>
/// <item>Cuando el cargo queda por debajo del mínimo correspondiente, permanece <b>sin grado asignado</b>.</item>
/// </list>
/// <para>Origen en el sistema PHP: los textos del formato detallado están en
/// <c>app/cargos/valoracion-adm.php:135-137</c> y <c>app/cargos/valoracion-taller.php:108-110</c>,
/// y la validación en <c>app/cargos/assets/js/valoracion-adm.js:858</c> y
/// <c>app/cargos/assets/js/valoracion-taller.js:755</c>. En el original ese control era una
/// validación de interfaz; aquí pasa a ser una regla de dominio que bloquea la persistencia.</para>
/// <para><b>Nota de alcanzabilidad (hecho verificado):</b> con los rangos de factores vigentes, la
/// suma de los mínimos de cada factor es 234 en administrativo (≥ 230) y 299 en planta/taller
/// (≥ 290). Es decir, ninguna valoración construida con factores válidos puede quedar por debajo del
/// umbral. El control sigue siendo obligatorio como <b>invariante defensiva</b>: protege frente a
/// cambios futuros del catálogo de factores, datos importados de otras fuentes y cargas parciales.
/// La prueba correspondiente en la suite de dominio fija esa cota para que cualquier relajación de
/// rangos que rompa el umbral sea visible de inmediato.</para>
/// </remarks>
public static class DetailedMinimumPolicy
{
    /// <summary>Puntaje mínimo obligatorio de la familia (230 administrativo, 290 planta/taller).</summary>
    public static int MinimumScoreFor(JobFamily family) => ValuationScheme.For(family).DetailedMinimumScore;

    /// <summary>Indica si el puntaje alcanza el mínimo obligatorio de la familia.</summary>
    public static bool IsMet(JobFamily family, int totalScore) => totalScore >= MinimumScoreFor(family);

    /// <summary>
    /// Exige que el puntaje alcance el mínimo obligatorio y lanza si no lo hace.
    /// Es la puerta que debe invocar cualquier camino de guardado.
    /// </summary>
    /// <exception cref="MinimumScoreNotMetException">El puntaje está por debajo del mínimo de la familia.</exception>
    public static void EnsureMet(JobFamily family, int totalScore)
    {
        var minimum = MinimumScoreFor(family);
        if (totalScore < minimum)
        {
            throw new MinimumScoreNotMetException(family, minimum, totalScore);
        }
    }

    /// <summary>
    /// Resuelve el grado de un puntaje aplicando el umbral mínimo: por debajo del mínimo devuelve
    /// <c>null</c> (cargo sin grado) aunque alguna banda de la escala cubra ese puntaje.
    /// </summary>
    /// <param name="family">Familia del cargo, que determina el umbral.</param>
    /// <param name="totalScore">Puntaje total de la valoración.</param>
    /// <param name="scale">Escala empresarial de grados.</param>
    public static string? AssignGrade(JobFamily family, int totalScore, GradeScale scale)
    {
        ArgumentNullException.ThrowIfNull(scale);

        return IsMet(family, totalScore) ? scale.AssignGrade(totalScore) : null;
    }

    /// <summary>
    /// Puntaje más bajo alcanzable con los rangos vigentes (suma de los mínimos de cada factor).
    /// Sirve como control de coherencia del catálogo frente al umbral obligatorio.
    /// </summary>
    public static int LowestReachableScore(JobFamily family) =>
        ValuationScheme.For(family).Factors.Sum(range => range.Minimum);
}
