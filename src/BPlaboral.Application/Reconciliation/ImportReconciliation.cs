using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Money;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Application.Reconciliation;

/// <summary>
/// Reconciliación determinista de un lote importado: ámbito, moneda, conteos, sumas y checksum.
/// </summary>
/// <remarks>
/// <para><b>Qué cuenta como «fila aceptada»:</b> toda fila que queda en el destino con estos valores
/// tras la ejecución, es decir <c>Create</c>, <c>Update</c> y <c>Unchanged</c>. Así, reimportar el
/// mismo lote produce las mismas sumas y el mismo checksum (<c>Unchanged</c> aporta el valor ya
/// persistido) y la comparación de dos ejecuciones detecta deriva real, no un artefacto del modo.
/// Las filas bloqueadas (sobrescritura sin confirmación) y las rechazadas no suman ni entran en el
/// checksum, porque su valor no está en el destino.</para>
/// <para><b>Decisiones de determinismo:</b> las líneas
/// <c>claveNatural|ingresoMensual|paqueteAnual</c> se ordenan con comparación ordinal antes de sumar y
/// de calcular el hash, y los importes se formatean con <c>0.00</c> invariante para que la escala de
/// entrada (<c>1200</c>, <c>1200.0</c>, <c>1200.00</c>) no altere el resultado. El checksum es
/// SHA-256 en hexadecimal minúscula: cambiar un solo importe o una sola clave cambia el valor.</para>
/// </remarks>
public sealed record ImportReconciliation(
    TenantId TenantId,
    OrganizationId OrganizationId,
    Currency Currency,
    int AcceptedRows,
    int BlockedRows,
    int RejectedRows,
    Money TotalMonthlyIncome,
    Money TotalAnnualPackage,
    string Checksum)
{
    /// <summary>
    /// Construye la reconciliación de un lote. Las filas deben pertenecer al ámbito; si alguna no
    /// pertenece se rechaza la operación completa (no se reconcilia un lote con datos ajenos).
    /// </summary>
    public static ImportReconciliation Create(
        ImportScope scope,
        Currency currency,
        IEnumerable<PayrollRecord> acceptedRecords,
        int blockedRows,
        int rejectedRows)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentNullException.ThrowIfNull(acceptedRecords);
        ArgumentOutOfRangeException.ThrowIfNegative(blockedRows);
        ArgumentOutOfRangeException.ThrowIfNegative(rejectedRows);

        var records = acceptedRecords as IReadOnlyList<PayrollRecord> ?? [.. acceptedRecords];

        foreach (var record in records)
        {
            if (!scope.AllowsCompany(record.Key.CompanyId))
            {
                throw new ArgumentException(
                    $"La fila {record.Key} pertenece a la empresa '{record.Key.CompanyId}', fuera del ámbito {scope}.",
                    nameof(acceptedRecords));
            }
        }

        var totalMonthly = 0m;
        var totalAnnual = 0m;
        var lines = new List<string>(records.Count);

        foreach (var record in records.OrderBy(FormatLine, StringComparer.Ordinal))
        {
            totalMonthly += record.MonthlyIncome;
            totalAnnual += record.AnnualPackage;
            lines.Add(FormatLine(record));
        }

        lines.Sort(StringComparer.Ordinal);

        return new ImportReconciliation(
            scope.TenantId,
            scope.OrganizationId,
            currency,
            records.Count,
            blockedRows,
            rejectedRows,
            new Money(totalMonthly, currency),
            new Money(totalAnnual, currency),
            ComputeChecksum(lines));
    }

    /// <summary>Línea estable de una fila para el checksum y para el orden de agregación.</summary>
    public static string FormatLine(PayrollRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);

        return string.Create(
            CultureInfo.InvariantCulture,
            $"{record.Key}|{record.MonthlyIncome:0.00}|{record.AnnualPackage:0.00}");
    }

    private static string ComputeChecksum(IEnumerable<string> sortedLines)
    {
        var payload = string.Join('\n', sortedLines);
        var digest = SHA256.HashData(Encoding.UTF8.GetBytes(payload));
        return Convert.ToHexStringLower(digest);
    }
}
