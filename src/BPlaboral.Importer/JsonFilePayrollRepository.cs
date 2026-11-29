using System.Text.Json;
using System.Text.Json.Serialization;
using BPlaboral.Application;
using BPlaboral.Application.Ports;

namespace BPlaboral.Importer;

/// <summary>
/// Repositorio de nómina en un archivo JSON, usado como destino de la importación mientras no exista
/// el almacén definitivo. Escribe siempre de forma atómica (archivo temporal + reemplazo).
/// </summary>
public sealed class JsonFilePayrollRepository : IPayrollRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private readonly string _path;
    private readonly Lock _gate = new();
    private Dictionary<PayrollNaturalKey, PayrollRecord>? _records;

    public JsonFilePayrollRepository(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
    }

    public Task<PayrollRecord?> FindAsync(PayrollNaturalKey key, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(key);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var records = Load();
            records.TryGetValue(key, out var record);
            return Task.FromResult(record);
        }
    }

    public Task SaveAsync(PayrollRecord record, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(record);
        cancellationToken.ThrowIfCancellationRequested();

        lock (_gate)
        {
            var records = Load();
            records[record.Key] = record;
            Persist(records);
        }

        return Task.CompletedTask;
    }

    private Dictionary<PayrollNaturalKey, PayrollRecord> Load()
    {
        if (_records is not null)
        {
            return _records;
        }

        var records = new Dictionary<PayrollNaturalKey, PayrollRecord>();
        if (File.Exists(_path))
        {
            string json;
            try
            {
                json = File.ReadAllText(_path);
            }
            catch (IOException ex)
            {
                throw new ImportSourceException($"No se pudo leer el almacén '{_path}': {ex.Message}", ex);
            }

            if (!string.IsNullOrWhiteSpace(json))
            {
                List<StoredPayrollRecord>? stored;
                try
                {
                    stored = JsonSerializer.Deserialize<List<StoredPayrollRecord>>(json, SerializerOptions);
                }
                catch (JsonException ex)
                {
                    throw new ImportSourceException($"El almacén '{_path}' no es un JSON válido: {ex.Message}", ex);
                }

                foreach (var item in stored ?? [])
                {
                    var record = item.ToRecord();
                    records[record.Key] = record;
                }
            }
        }

        _records = records;
        return records;
    }

    private void Persist(Dictionary<PayrollNaturalKey, PayrollRecord> records)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var payload = records.Values
            .OrderBy(record => record.Key.CompanyId, StringComparer.Ordinal)
            .ThenBy(record => record.Key.EmployeeDocument, StringComparer.Ordinal)
            .ThenBy(record => record.Key.Period, StringComparer.Ordinal)
            .Select(StoredPayrollRecord.FromRecord)
            .ToList();

        var json = JsonSerializer.Serialize(payload, SerializerOptions);
        var temporaryPath = _path + ".tmp";

        try
        {
            File.WriteAllText(temporaryPath, json);
            File.Move(temporaryPath, _path, overwrite: true);
        }
        catch (IOException ex)
        {
            throw new ImportSourceException($"No se pudo escribir el almacén '{_path}': {ex.Message}", ex);
        }
        catch (UnauthorizedAccessException ex)
        {
            throw new ImportSourceException($"Sin permisos para escribir el almacén '{_path}': {ex.Message}", ex);
        }
    }

    /// <summary>Representación serializable de un registro de nómina.</summary>
    private sealed class StoredPayrollRecord
    {
        public string CompanyId { get; set; } = string.Empty;

        public string EmployeeDocument { get; set; } = string.Empty;

        public string Period { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string DepartmentName { get; set; } = string.Empty;

        public string JobName { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public decimal MonthlyIncome { get; set; }

        public decimal AnnualPackage { get; set; }

        public static StoredPayrollRecord FromRecord(PayrollRecord record) => new()
        {
            CompanyId = record.Key.CompanyId,
            EmployeeDocument = record.Key.EmployeeDocument,
            Period = record.Key.Period,
            EmployeeName = record.EmployeeName,
            DepartmentName = record.DepartmentName,
            JobName = record.JobName,
            Grade = record.Grade,
            MonthlyIncome = record.MonthlyIncome,
            AnnualPackage = record.AnnualPackage
        };

        public PayrollRecord ToRecord() => new(
            new PayrollNaturalKey(CompanyId, EmployeeDocument, Period),
            EmployeeName,
            DepartmentName,
            JobName,
            Grade,
            MonthlyIncome,
            AnnualPackage);
    }
}
