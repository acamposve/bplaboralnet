using BPlaboral.Application.Ports;

namespace BPlaboral.Application.Adapters;

/// <summary>
/// Repositorio en memoria para previsualizaciones y pruebas.
/// No se usa para persistencia real: la importación definitiva usa el repositorio configurado en la consola.
/// </summary>
public sealed class InMemoryPayrollRepository : IPayrollRepository
{
    private readonly Dictionary<PayrollNaturalKey, PayrollRecord> _records = [];
    private readonly Lock _gate = new();

    public InMemoryPayrollRepository()
    {
    }

    public InMemoryPayrollRepository(IEnumerable<PayrollRecord> seed)
    {
        ArgumentNullException.ThrowIfNull(seed);

        foreach (var record in seed)
        {
            _records[record.Key] = record;
        }
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _records.Count;
            }
        }
    }

    public Task<PayrollRecord?> FindAsync(PayrollNaturalKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _records.TryGetValue(key, out var record);
            return Task.FromResult(record);
        }
    }

    public Task SaveAsync(PayrollRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            _records[record.Key] = record;
        }

        return Task.CompletedTask;
    }

    public IReadOnlyCollection<PayrollRecord> Snapshot()
    {
        lock (_gate)
        {
            return [.. _records.Values];
        }
    }
}
