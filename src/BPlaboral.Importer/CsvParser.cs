using System.Text;
using BPlaboral.Application.Ports;

namespace BPlaboral.Importer;

/// <summary>Registro CSV con la línea física donde empieza, para poder informar errores por fila.</summary>
public sealed record CsvRecord(int LineNumber, IReadOnlyList<string> Fields);

/// <summary>Lector CSV mínimo con soporte de campos entrecomillados.</summary>
public static class CsvParser
{
    public static IReadOnlyList<CsvRecord> Parse(string content, string sourceName)
    {
        ArgumentNullException.ThrowIfNull(content);
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);

        var records = new List<CsvRecord>();
        var fields = new List<string>();
        var current = new StringBuilder();
        var inQuotes = false;
        var line = 1;
        var recordStartLine = 1;
        var fieldHasContent = false;

        for (var i = 0; i < content.Length; i++)
        {
            var character = content[i];

            if (inQuotes)
            {
                if (character == '"')
                {
                    if (i + 1 < content.Length && content[i + 1] == '"')
                    {
                        current.Append('"');
                        fieldHasContent = true;
                        i++;
                    }
                    else
                    {
                        inQuotes = false;
                    }
                }
                else
                {
                    if (character == '\n')
                    {
                        line++;
                    }

                    current.Append(character);
                    fieldHasContent = true;
                }

                continue;
            }

            switch (character)
            {
                case '"':
                    inQuotes = true;
                    break;
                case ',':
                    fields.Add(current.ToString());
                    current.Clear();
                    fieldHasContent = false;
                    break;
                case '\r':
                    break;
                case '\n':
                    fields.Add(current.ToString());
                    current.Clear();
                    records.Add(new CsvRecord(recordStartLine, [.. fields]));
                    fields.Clear();
                    fieldHasContent = false;
                    line++;
                    recordStartLine = line;
                    break;
                default:
                    current.Append(character);
                    fieldHasContent = true;
                    break;
            }
        }

        if (inQuotes)
        {
            throw new ImportSourceException(
                $"El archivo '{sourceName}' tiene una comilla sin cerrar a partir de la línea {recordStartLine}.");
        }

        if (fieldHasContent || fields.Count > 0 || current.Length > 0)
        {
            fields.Add(current.ToString());
            records.Add(new CsvRecord(recordStartLine, [.. fields]));
        }

        return records
            .Where(record => record.Fields.Count > 1 || !string.IsNullOrWhiteSpace(record.Fields[0]))
            .ToList();
    }
}
