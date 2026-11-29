using BPlaboral.Application.Ports;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Application.Adapters;

/// <summary>
/// Repositorio en memoria para previsualizaciones y pruebas.
/// No se usa para persistencia real: la importación definitiva usa el repositorio configurado en la consola.
/// </summary>
/// <remarks>
/// El almacenamiento está particionado por inquilino y organización, y cada operación exige el ámbito y
/// comprueba que la empresa implicada esté permitida. Así un repositorio de pruebas no puede servir
/// para demostrar un aislamiento que el código no cumple.
/// </remarks>
public sealed class InMemoryPayrollRepository : IPayrollRepository
{
    private readonly Dictionary<ScopedKey, PayrollRecord> _records = [];
    private readonly Lock _gate = new();

    public InMemoryPayrollRepository()
    {
    }

    public InMemoryPayrollRepository(ImportScope scope, IEnumerable<PayrollRecord> seed)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(seed);

        foreach (var record in seed)
        {
            EnsureInScope(scope, record.Key);
            _records[ToKey(scope, record.Key)] = record;
        }
    }

    public Task<PayrollRecord?> FindAsync(
        ImportScope scope,
        PayrollNaturalKey key,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        EnsureInScope(scope, key);

        lock (_gate)
        {
            _records.TryGetValue(ToKey(scope, key), out var record);
            return Task.FromResult(record);
        }
    }

    public Task SaveAsync(
        ImportScope scope,
        PayrollRecord record,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(record);
        cancellationToken.ThrowIfCancellationRequested();

        EnsureInScope(scope, record.Key);

        lock (_gate)
        {
            _records[ToKey(scope, record.Key)] = record;
        }

        return Task.CompletedTask;
    }

    /// <summary>Registros almacenados en el ámbito, para diagnóstico y pruebas.</summary>
    public IReadOnlyCollection<PayrollRecord> Snapshot(ImportScope scope)
    {
        ArgumentNullException.ThrowIfNull(scope);

        lock (_gate)
        {
            return
            [
                .. _records
                    .Where(entry => entry.Key.TenantId.Equals(scope.TenantId)
                        && entry.Key.OrganizationId.Equals(scope.OrganizationId))
                    .Select(entry => entry.Value)
            ];
        }
    }

    /// <summary>Número de registros del ámbito, para diagnóstico y pruebas.</summary>
    public int Count(ImportScope scope) => Snapshot(scope).Count;

    private static ScopedKey ToKey(ImportScope scope, PayrollNaturalKey key) =>
        new(scope.TenantId, scope.OrganizationId, key);

    private static void EnsureInScope(ImportScope scope, PayrollNaturalKey key)
    {
        if (!scope.AllowsCompany(key.CompanyId))
        {
            throw new ArgumentException(
                $"La empresa '{key.CompanyId}' de la clave {key} no pertenece al ámbito {scope}.",
                nameof(key));
        }
    }

    private readonly record struct ScopedKey(TenantId TenantId, OrganizationId OrganizationId, PayrollNaturalKey NaturalKey);
}
