namespace BPlaboral.Application.Ports;

/// <summary>
/// Puerto de persistencia de los registros de nómina.
/// </summary>
public interface IPayrollRepository
{
    /// <summary>Busca un registro por clave natural; <c>null</c> si no existe.</summary>
    Task<PayrollRecord?> FindAsync(PayrollNaturalKey key, CancellationToken cancellationToken = default);

    /// <summary>Inserta o actualiza el registro según su clave natural.</summary>
    Task SaveAsync(PayrollRecord record, CancellationToken cancellationToken = default);
}
