using BPlaboral.Application;
using BPlaboral.Application.Ports;
using BPlaboral.Domain;
using BPlaboral.Importer;

const int ExitOk = 0;
const int ExitUsage = 2;
const int ExitAttentionRequired = 3;
const int ExitSourceError = 4;
const int ExitDomainError = 5;

string? source = null;
string dataPath = "payroll.json";
var apply = false;
var confirmOverwrite = false;
var showHelp = false;
var argumentErrors = new List<string>();

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--source":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--source requiere una ruta de archivo.");
                break;
            }

            source = args[++i];
            break;

        case "--data":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--data requiere una ruta de archivo.");
                break;
            }

            dataPath = args[++i];
            break;

        case "--apply":
            apply = true;
            break;

        case "--confirm-overwrite":
            confirmOverwrite = true;
            break;

        case "--help":
        case "-h":
            showHelp = true;
            break;

        default:
            argumentErrors.Add($"Argumento no reconocido: '{args[i]}'.");
            break;
    }
}

if (showHelp)
{
    ConsoleReportWriter.WriteUsage(Console.Out);
    return ExitOk;
}

if (argumentErrors.Count == 0 && source is null)
{
    argumentErrors.Add("Falta --source.");
}

if (confirmOverwrite && !apply)
{
    argumentErrors.Add("--confirm-overwrite solo tiene sentido junto con --apply.");
}

if (argumentErrors.Count > 0)
{
    foreach (var error in argumentErrors)
    {
        Console.Error.WriteLine(error);
    }

    Console.Error.WriteLine();
    ConsoleReportWriter.WriteUsage(Console.Error);
    return ExitUsage;
}

var options = new ImportOptions
{
    DryRun = !apply,
    ConfirmOverwrite = confirmOverwrite
};

IPayrollRecordSource recordSource = new CsvPayrollRecordSource();
IPayrollRepository repository = new JsonFilePayrollRepository(dataPath);
var useCase = new ImportPayrollUseCase(recordSource, repository);

try
{
    var report = await useCase.ExecuteAsync(source!, options);
    ConsoleReportWriter.Write(report, Console.Out);

    if (report.Blocked > 0 || report.Rejected > 0)
    {
        return ExitAttentionRequired;
    }

    return ExitOk;
}
catch (ImportSourceException ex)
{
    Console.Error.WriteLine($"Error de origen/almacén: {ex.Message}");
    return ExitSourceError;
}
catch (BPlaboralDomainException ex)
{
    Console.Error.WriteLine($"Error de dominio: {ex.Message}");
    return ExitDomainError;
}
