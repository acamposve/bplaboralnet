using BPlaboral.Application;
using BPlaboral.Application.Adapters;
using BPlaboral.Application.Ports;

namespace BPlaboral.Api;

/// <summary>Origen de filas ya materializadas, usado por la previsualización por HTTP.</summary>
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

/// <summary>Repositorio efímero reutilizado entre peticiones de previsualización.</summary>
public sealed class PreviewRepositoryHolder
{
    public InMemoryPayrollRepository Repository { get; } = new();
}
