using BPlaboral.Application;
using BPlaboral.Application.Adapters;
using BPlaboral.Application.Ports;

namespace BPlaboral.Api;

/// <summary>Origen de filas ya materializadas, usado por la importación por HTTP.</summary>
public sealed class StaticPayrollRecordSource : IPayrollRecordSource
{
    private readonly IReadOnlyList<PayrollImportRow> _rows;

    public StaticPayrollRecordSource(IReadOnlyList<PayrollImportRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);
        _rows = rows;
    }

    public Task<IReadOnlyList<PayrollImportRow>> ReadAsync(string source, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(_rows);
    }
}

/// <summary>
/// Repositorio en memoria reutilizado entre peticiones de importación.
/// </summary>
/// <remarks>
/// Es el almacén provisional de la API: los datos viven mientras el proceso está en marcha y
/// desaparecen al reiniciarlo. No es persistencia real; sirve para demostrar el flujo completo
/// (previsualizar, aplicar, reimportar y comparar checksums).
/// </remarks>
public sealed class ImportRepositoryHolder
{
    public InMemoryPayrollRepository Repository { get; } = new();
}
