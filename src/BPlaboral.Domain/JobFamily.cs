namespace BPlaboral.Domain;

/// <summary>
/// Familia de cargo usada por el motor de valoración.
/// Los valores 1 y 2 coinciden con la columna <c>categoria</c> de las tablas
/// <c>tipo_escala_empresarial</c> y <c>departamentos</c> del sistema PHP original
/// (app/cargos/class.crud.php:1312 usa <c>categoria = 1</c> para administrativos y
/// app/cargos/class.crud.php:1331 usa <c>categoria = 2</c> para planta/taller).
/// </summary>
public enum JobFamily
{
    /// <summary>Administrativos, supervisión y gerenciales: 14 factores.</summary>
    Administrative = 1,

    /// <summary>Planta, taller y fábrica: 12 factores (sin supervisión ni responsabilidad financiera).</summary>
    PlantWorkshop = 2
}
