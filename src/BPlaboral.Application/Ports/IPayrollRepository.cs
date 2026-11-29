using BPlaboral.Application.Tenancy;

namespace BPlaboral.Application.Ports;

/// <summary>
/// Puerto de persistencia de los registros de nómina, siempre acotado por ámbito.
/// </summary>
/// <remarks>
/// <b>REGLA DE AISLAMIENTO:</b> el ámbito es un parámetro obligatorio de toda lectura y escritura, de
/// modo que no existe una sobrecarga «sin ámbito» que pueda cruzar inquilinos por omisión. Cada
/// implementación debe (a) rechazar claves y registros cuya empresa no esté permitida en el ámbito y
/// (b) particionar el almacenamiento por inquilino y organización.
/// </remarks>
public interface IPayrollRepository
{
    /// <summary>
    /// Busca un registro por clave natural dentro del ámbito; <c>null</c> si no existe.
    /// </summary>
    /// <exception cref="ArgumentException">Si la empresa de la clave no pertenece al ámbito.</exception>
    Task<PayrollRecord?> FindAsync(
        ImportScope scope,
        PayrollNaturalKey key,
        CancellationToken cancellationToken = default);

    /// <summary>Inserta o actualiza el registro según su clave natural, dentro del ámbito.</summary>
    /// <exception cref="ArgumentException">Si la empresa del registro no pertenece al ámbito.</exception>
    Task SaveAsync(
        ImportScope scope,
        PayrollRecord record,
        CancellationToken cancellationToken = default);
}
