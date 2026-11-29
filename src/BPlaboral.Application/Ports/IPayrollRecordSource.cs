namespace BPlaboral.Application.Ports;

/// <summary>
/// Puerto de lectura del origen de datos históricos (CSV, base de datos legada, exportación de Excel...).
/// </summary>
public interface IPayrollRecordSource
{
    /// <summary>
    /// Lee las filas del origen. Los errores de acceso al origen deben propagarse como
    /// <see cref="ImportSourceException"/>; no se admiten capturas genéricas que oculten fallos.
    /// </summary>
    Task<IReadOnlyList<PayrollImportRow>> ReadAsync(string source, CancellationToken cancellationToken = default);
}

/// <summary>
/// Error de acceso o formato del origen de datos que impide importar.
/// </summary>
public sealed class ImportSourceException : Exception
{
    public ImportSourceException(string message)
        : base(message)
    {
    }

    public ImportSourceException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}
