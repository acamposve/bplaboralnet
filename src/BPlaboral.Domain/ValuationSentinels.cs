namespace BPlaboral.Domain;

/// <summary>
/// Valores centinela de la interfaz PHP original.
/// </summary>
public static class ValuationSentinels
{
    /// <summary>
    /// Centinela <c>999</c>: marca "acreditación por experiencia laboral", no un puntaje.
    /// </summary>
    /// <remarks>
    /// Evidencia en el código PHP original (carpeta de solo lectura <c>C:\proyectos\bpl\app</c>):
    /// <list type="bullet">
    /// <item>app/cargos/valoracion-taller.php:386-388 — opción oculta
    /// <c>radio_Edu20 ... value="999"</c>, marcada cuando <c>$acreditacion == "1"</c>, en la tabla
    /// "Asigne el puntaje" (<c>tbleducacion2</c>) asociada al bloque de
    /// "ACREDITACIÓN POR EXPERIENCIA LABORAL" (valoración-taller.php:355-362).</item>
    /// <item>app/cargos/assets/js/valoracion-adm.js:161-165 y valoracion-taller.js:177-181 —
    /// al elegir 999 el campo <c>educacion</c> se vuelve editable y se fuerza a 0.</item>
    /// <item>app/cargos/class.crud.php:277-282 (admin) y 398-403 (taller) — si
    /// <c>$_POST['radio_Edu'][0] == "999"</c> entonces <c>acreditacion = 1</c>; en caso contrario 0.</item>
    /// </list>
    /// Conclusión observada: 999 nunca es un puntaje. El JavaScript lo sustituye por 0 antes de sumar
    /// (<c>sumPuntaje()</c>, valoracion-adm.js:400-441) y el PHP solo persiste la marca
    /// <c>acreditacion</c>. El puntaje de educación se digita manualmente y sigue sujeto al rango
    /// del factor (valoracion-adm.js:449; valoracion-taller.js:416).
    /// </remarks>
    public const int EducationCreditByLaborExperience = 999;
}
