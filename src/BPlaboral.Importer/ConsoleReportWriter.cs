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
        writer.WriteLine(report.DryRun
            ? "Modo: SIMULACIÓN (--dry-run). No se escribió ningún dato."
            : "Modo: APLICAR (--apply).");
        writer.WriteLine();

        if (report.Issues.Count > 0)
        {
            writer.WriteLine("Errores por fila:");
            foreach (var issue in report.Issues)
            {
                writer.WriteLine($"  línea {issue.LineNumber} [{issue.Stage}] {issue.Code}: {issue.Message}");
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

        if (report.Blocked > 0)
        {
            writer.WriteLine("Hay sobrescrituras bloqueadas: repita con --confirm-overwrite solo si el dueño del producto lo autorizó.");
        }
    }

    public static void WriteUsage(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);

        var text = new StringBuilder();
        text.AppendLine("BPlaboral.Importer — importación de nómina histórica (etapas: leer → mapear → validar → previsualizar → aplicar)");
        text.AppendLine();
        text.AppendLine("Uso:");
        text.AppendLine("  BPlaboral.Importer --source <archivo.csv> [--data <almacen.json>] [--apply] [--confirm-overwrite]");
        text.AppendLine();
        text.AppendLine("Opciones:");
        text.AppendLine("  --source <ruta>          CSV de origen (obligatorio).");
        text.AppendLine("  --data <ruta>            Almacén JSON de destino (obligatorio con --apply; por defecto payroll.json).");
        text.AppendLine("  --apply                  Escribe los cambios. Sin esta opción la ejecución es una simulación.");
        text.AppendLine("  --confirm-overwrite      Autoriza sobrescribir registros existentes con datos distintos.");
        text.AppendLine("  --help                   Muestra esta ayuda.");
        text.AppendLine();
        text.AppendLine("Códigos de salida: 0 correcto; 2 uso incorrecto; 3 filas rechazadas o sobrescrituras bloqueadas;");
        text.AppendLine("                   4 error de origen/almacén; 5 error de dominio.");
        writer.Write(text.ToString());
    }
}
