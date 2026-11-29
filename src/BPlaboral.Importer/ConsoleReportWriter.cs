using System.Globalization;
using System.Text;
using BPlaboral.Application;

namespace BPlaboral.Importer;

/// <summary>Presenta el informe de importación en la consola, con una línea por fila y el resumen final.</summary>
public static class ConsoleReportWriter
{
    public static void Write(ImportReport report, TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(report);
        ArgumentNullException.ThrowIfNull(writer);

        writer.WriteLine($"Origen: {report.Source}");
        writer.WriteLine($"Etapa final: {report.Stage}");
        writer.WriteLine(report.Scope is null
            ? "Ámbito: (no resuelto)"
            : $"Ámbito: inquilino={report.Scope.TenantId} organización={report.Scope.OrganizationId} " +
                $"empresas={string.Join(", ", report.Scope.CompanyIds.Order(StringComparer.OrdinalIgnoreCase))}");
        writer.WriteLine(report.Reconciliation is null
            ? "Moneda: (no aplicable)"
            : $"Moneda: {report.Reconciliation.Currency}");
        writer.WriteLine($"Llamador: {report.CallerId ?? "(desconocido)"}");
        writer.WriteLine(report.DryRun
            ? "Modo: SIMULACIÓN (--dry-run). No se escribió ningún dato."
            : "Modo: APLICAR (--apply).");
        writer.WriteLine();

        if (!report.Authorized)
        {
            writer.WriteLine($"DENEGADO: {report.DenialReason}");
            writer.WriteLine();
            return;
        }

        if (report.Issues.Count > 0)
        {
            writer.WriteLine("Errores por fila:");
            foreach (var issue in report.Issues)
            {
                writer.WriteLine($"  línea {issue.LineNumber} [{issue.Stage}] {issue.Code}: {issue.Message}");
            }

            writer.WriteLine();

            writer.WriteLine("Errores por código:");
            foreach (var summary in report.ErrorSummary)
            {
                writer.WriteLine($"  {summary.Code}: {summary.Count}");
            }

            writer.WriteLine();
        }

        writer.WriteLine("Decisiones por fila:");
        foreach (var row in report.Rows)
        {
            writer.WriteLine($"  línea {row.LineNumber}: {row.Decision} — {row.Detail}");
        }

        writer.WriteLine();
        writer.WriteLine(string.Create(
            CultureInfo.InvariantCulture,
            $"Resumen: total={report.TotalRows} crear={report.Created} actualizar={report.Updated} " +
            $"sin-cambios={report.Unchanged} bloqueadas={report.Blocked} rechazadas={report.Rejected}"));

        if (report.Reconciliation is { } reconciliation)
        {
            writer.WriteLine("Reconciliación:");
            writer.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  aceptadas={reconciliation.AcceptedRows} bloqueadas={reconciliation.BlockedRows} " +
                $"rechazadas={reconciliation.RejectedRows}"));
            writer.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  suma ingreso mensual={reconciliation.TotalMonthlyIncome.Amount:0.00} {reconciliation.Currency}"));
            writer.WriteLine(string.Create(
                CultureInfo.InvariantCulture,
                $"  suma paquete anual={reconciliation.TotalAnnualPackage.Amount:0.00} {reconciliation.Currency}"));
            writer.WriteLine($"  checksum SHA-256={reconciliation.Checksum}");
        }

        if (report.Blocked > 0)
        {
            writer.WriteLine("Hay sobrescrituras bloqueadas: repita con --confirm-overwrite solo si el dueño del producto lo autorizó.");
        }
    }

    public static void WriteUsage(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        var text = new StringBuilder();
        text.AppendLine("BPlaboral.Importer — importación de nómina histórica");
        text.AppendLine("(etapas: autorizar → leer → mapear → validar → previsualizar → aplicar)");
        text.AppendLine();
        text.AppendLine("Uso:");
        text.AppendLine("  BPlaboral.Importer --source <archivo.csv> --tenant <inquilino> --organization <organización>");
        text.AppendLine("                    --company <empresa> [--company <empresa>...] --currency <ISO 4217>");
        text.AppendLine("                    --caller <llamador> [--data <almacen.json>] [--dry-run|--apply] [--confirm-overwrite]");
        text.AppendLine();
        text.AppendLine("Opciones:");
        text.AppendLine("  --source <ruta>          CSV de origen (obligatorio).");
        text.AppendLine("  --tenant <id>            Inquilino del ámbito (obligatorio).");
        text.AppendLine("  --organization <id>      Organización del ámbito (obligatorio).");
        text.AppendLine("  --company <id>           Empresa permitida en el ámbito; repetible y obligatorio al menos una.");
        text.AppendLine("                           Toda fila con otra empresa se rechaza con COMPANY_OUT_OF_SCOPE.");
        text.AppendLine("  --currency <código>      Moneda del lote, ISO 4217 en mayúsculas (obligatorio).");
        text.AppendLine("  --caller <id>            Llamador cuya autorización se comprueba (obligatorio).");
        text.AppendLine("  --data <ruta>            Almacén JSON de destino (por defecto payroll.json).");
        text.AppendLine("  --dry-run                Simula la importación (comportamiento por defecto).");
        text.AppendLine("  --apply                  Escribe los cambios.");
        text.AppendLine("  --confirm-overwrite      Autoriza sobrescribir registros existentes con datos distintos.");
        text.AppendLine("  --help                   Muestra esta ayuda.");
        text.AppendLine();
        text.AppendLine("Autorización local provisional: se reconoce un único llamador, 'local-importer', para las");
        text.AppendLine("capacidades payroll.import.preview y payroll.import.apply en el ámbito indicado. Cualquier otro");
        text.AppendLine("llamador se deniega. Este modelo se sustituirá por el contrato de identidad del Enterprise Core.");
        text.AppendLine();
        text.AppendLine("Importes: dígitos con punto decimal y hasta 2 decimales (1234.56). No se admiten separador de");
        text.AppendLine("miles, coma decimal, signos ni exponentes; esos valores se rechazan con AMOUNT_FORMAT_INVALID.");
        text.AppendLine();
        text.AppendLine("Códigos de salida: 0 correcto; 2 uso incorrecto; 3 filas rechazadas o sobrescrituras bloqueadas;");
        text.AppendLine("                   4 error de origen/almacén; 5 error de dominio; 6 autorización denegada.");
        writer.Write(text.ToString());
    }
}
