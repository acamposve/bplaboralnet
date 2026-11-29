using System.Text;
using BPlaboral.Application;
using BPlaboral.Application.Ports;

namespace BPlaboral.Importer;

/// <summary>
/// Lector CSV del archivo histórico de nómina.
/// Formato esperado: primera línea con encabezados y separador coma; admite campos entrecomillados
/// con comillas dobles escapadas (<c>""</c>).
/// </summary>
/// <remarks>
/// Columnas obligatorias (sin distinguir mayúsculas):
/// <c>companyId</c>, <c>employeeDocument</c>, <c>employeeName</c>, <c>departmentName</c>,
/// <c>jobName</c>, <c>grade</c>, <c>monthlyIncome</c>, <c>annualPackage</c>, <c>period</c>.
/// </remarks>
public sealed class CsvPayrollRecordSource : IPayrollRecordSource
{
    private static readonly string[] RequiredColumns =
    [
        "companyId", "employeeDocument", "employeeName", "departmentName",
        "jobName", "grade", "monthlyIncome", "annualPackage", "period"
    ];

    public async Task<IReadOnlyList<PayrollImportRow>> ReadAsync(
        string source,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(source);

        if (!File.Exists(source))
        {
            throw new ImportSourceException($"No existe el archivo de origen '{source}'.");
        }

        string content;
        try
        {
            content = await File.ReadAllTextAsync(source, Encoding.UTF8, cancellationToken).ConfigureAwait(false);
        }
        catch (IOException ex)
        {
            throw new ImportSourceException($"No se pudo leer el archivo de origen '{source}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new ImportSourceException($"Sin permisos para leer el archivo de origen '{source}': {ex.Message}", ex);
        }

        var records = CsvParser.Parse(content, source);
        if (records.Count == 0)
        {
            throw new ImportSourceException($"El archivo de origen '{source}' está vacío o no tiene encabezados.");
        }

        var header = records[0];
        var index = MapHeader(header, source);

        var rows = new List<PayrollImportRow>(records.Count - 1);
        for (var i = 1; i < records.Count; i++)
        {
            var record = records[i];
            rows.Add(new PayrollImportRow(
                record.LineNumber,
                Field(record, index["companyid"], "companyId", source),
                Field(record, index["employeedocument"], "employeeDocument", source),
                Field(record, index["employeename"], "employeeName", source),
                Field(record, index["departmentname"], "departmentName", source),
                Field(record, index["jobname"], "jobName", source),
                Field(record, index["grade"], "grade", source),
                Field(record, index["monthlyincome"], "monthlyIncome", source),
                Field(record, index["annualpackage"], "annualPackage", source),
                Field(record, index["period"], "period", source)));
        }

        return rows;
    }

    private static Dictionary<string, int> MapHeader(CsvRecord header, string source)
    {
        var index = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
        for (var i = 0; i < header.Fields.Count; i++)
        {
            var name = header.Fields[i].Trim();
            if (name.Length > 0)
            {
                index.TryAdd(name, i);
            }
        }

        var missing = RequiredColumns.Where(column => !index.ContainsKey(column)).ToArray();
        if (missing.Length > 0)
        {
            throw new ImportSourceException(
                $"El archivo '{source}' no tiene las columnas obligatorias: {string.Join(", ", missing)}.");
        }

        return index;
    }

    private static string Field(CsvRecord record, int fieldIndex, string columnName, string source)
    {
        if (fieldIndex >= record.Fields.Count)
        {
            // La ausencia se representa como vacío para que el caso de uso genere una issue
            // asociada a la línea. Así una fila corta no aborta ni oculta el resto del lote.
            return string.Empty;
        }

        return record.Fields[fieldIndex];
    }
}
