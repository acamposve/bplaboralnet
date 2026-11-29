using System.Text.Json;
using System.Text.Json.Serialization;
using BPlaboral.Application;
using BPlaboral.Application.Ports;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Importer;

/// <summary>
/// Repositorio de nómina en un archivo JSON, usado como destino de la importación mientras no exista
/// el almacén definitivo. Escribe siempre de forma atómica (archivo temporal + reemplazo).
/// </summary>
/// <remarks>
/// El almacenamiento está particionado por inquilino y organización, y cada operación exige el ámbito y
/// comprueba que la empresa esté permitida. Un archivo escrito por una versión anterior (sin inquilino
/// ni organización) se rechaza en lugar de asignarlo a un ámbito por defecto: asignar datos históricos
/// al primer inquilino que los lea sería una fuga entre clientes.
/// </remarks>
public sealed class JsonFilePayrollRepository : IPayrollRepository
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        DefaultIgnoreCondition = JsonIgnoreCondition.Never
    };

    private readonly string _path;
    private readonly Lock _gate = new();
    private Dictionary<ScopedKey, PayrollRecord>? _records;

    public JsonFilePayrollRepository(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        _path = path;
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
            var records = Load();
            records.TryGetValue(ToKey(scope, key), out var record);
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
            var records = Load();
            records[ToKey(scope, record.Key)] = record;
            Persist(records);
        }

        return Task.CompletedTask;
    }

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

    private Dictionary<ScopedKey, PayrollRecord> Load()
    {
        if (_records is not null)
        {
            return _records;
        }

        var records = new Dictionary<ScopedKey, PayrollRecord>();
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
                    var record = item.ToRecord(_path);
                    var key = new ScopedKey(item.Tenant(), item.Organization(), record.Key);
                    records[key] = record;
                }
            }
        }

        _records = records;
        return records;
    }

    private void Persist(Dictionary<ScopedKey, PayrollRecord> records)
    {
        var directory = Path.GetDirectoryName(Path.GetFullPath(_path));
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        var payload = records
            .OrderBy(entry => entry.Key.TenantId.Value, StringComparer.Ordinal)
            .ThenBy(entry => entry.Key.OrganizationId.Value, StringComparer.Ordinal)
            .ThenBy(entry => entry.Key.NaturalKey.CompanyId, StringComparer.Ordinal)
            .ThenBy(entry => entry.Key.NaturalKey.EmployeeDocument, StringComparer.Ordinal)
            .ThenBy(entry => entry.Key.NaturalKey.Period, StringComparer.Ordinal)
            .Select(entry => StoredPayrollRecord.FromRecord(entry.Key, entry.Value))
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

    /// <summary>Representación serializable de un registro de nómina, con su ámbito.</summary>
    private sealed class StoredPayrollRecord
    {
        public string TenantId { get; set; } = string.Empty;

        public string OrganizationId { get; set; } = string.Empty;

        public string CompanyId { get; set; } = string.Empty;

        public string EmployeeDocument { get; set; } = string.Empty;

        public string Period { get; set; } = string.Empty;

        public string EmployeeName { get; set; } = string.Empty;

        public string DepartmentName { get; set; } = string.Empty;

        public string JobName { get; set; } = string.Empty;

        public string Grade { get; set; } = string.Empty;

        public decimal MonthlyIncome { get; set; }

        public decimal AnnualPackage { get; set; }

        public static StoredPayrollRecord FromRecord(ScopedKey key, PayrollRecord record) => new()
        {
            TenantId = key.TenantId.Value,
            OrganizationId = key.OrganizationId.Value,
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

        public TenantId Tenant() => new(TenantId);

        public OrganizationId Organization() => new(OrganizationId);

        public PayrollRecord ToRecord(string path)
        {
            if (string.IsNullOrWhiteSpace(TenantId) || string.IsNullOrWhiteSpace(OrganizationId))
            {
                throw new ImportSourceException(
                    $"El almacén '{path}' contiene registros sin inquilino u organización. " +
                    "Vuelva a importar los datos con un ámbito explícito: no se asignan registros históricos a un ámbito por defecto.");
            }

            return new PayrollRecord(
                new PayrollNaturalKey(CompanyId, EmployeeDocument, Period),
                EmployeeName,
                DepartmentName,
                JobName,
                Grade,
                MonthlyIncome,
                AnnualPackage);
        }
    }

    private readonly record struct ScopedKey(TenantId TenantId, OrganizationId OrganizationId, PayrollNaturalKey NaturalKey);
}
