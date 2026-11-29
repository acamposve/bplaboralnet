using BPlaboral.Application;
using BPlaboral.Application.Authorization;
using BPlaboral.Application.Ports;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain;
using BPlaboral.Domain.Money;
using BPlaboral.Domain.Tenancy;
using BPlaboral.Importer;

const int ExitOk = 0;
const int ExitUsage = 2;
const int ExitAttentionRequired = 3;
const int ExitSourceError = 4;
const int ExitDomainError = 5;
const int ExitDenied = 6;

// Único llamador reconocido por el autorizador local provisional. Cuando exista el Enterprise Core,
// la consola pedirá credenciales reales y este concepto desaparecerá.
const string LocalCaller = "local-importer";

string? source = null;
string dataPath = "payroll.json";
string? tenant = null;
string? organization = null;
string? currencyCode = null;
string? caller = null;
var companyIds = new List<string>();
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

        case "--tenant":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--tenant requiere un identificador de inquilino.");
                break;
            }

            tenant = args[++i];
            break;

        case "--organization":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--organization requiere un identificador de organización.");
                break;
            }

            organization = args[++i];
            break;

        case "--company":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--company requiere un identificador de empresa.");
                break;
            }

            companyIds.Add(args[++i]);
            break;

        case "--currency":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--currency requiere un código ISO 4217 de 3 letras.");
                break;
            }

            currencyCode = args[++i];
            break;

        case "--caller":
            if (i + 1 >= args.Length)
            {
                argumentErrors.Add("--caller requiere un identificador de llamador.");
                break;
            }

            caller = args[++i];
            break;

        case "--apply":
            apply = true;
            break;

        case "--dry-run":
            apply = false;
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

if (source is null)
{
    argumentErrors.Add("Falta --source.");
}

if (tenant is null)
{
    argumentErrors.Add("Falta --tenant (inquilino del ámbito de importación).");
}

if (organization is null)
{
    argumentErrors.Add("Falta --organization (organización del ámbito de importación).");
}

if (companyIds.Count == 0)
{
    argumentErrors.Add("Falta al menos un --company (empresa permitida en el ámbito).");
}

if (currencyCode is null)
{
    argumentErrors.Add("Falta --currency (código ISO 4217, por ejemplo USD).");
}

if (caller is null)
{
    argumentErrors.Add("Falta --caller (llamador que debe estar autorizado).");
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

ImportScope scope;
Currency currency;

try
{
    scope = new ImportScope(new TenantId(tenant!), new OrganizationId(organization!), companyIds);
}
catch (ArgumentException ex)
{
    Console.Error.WriteLine($"Ámbito inválido: {ex.Message}");
    return ExitUsage;
}

if (!Currency.TryCreate(currencyCode, out currency))
{
    Console.Error.WriteLine(
        $"Moneda inválida: '{currencyCode}'. Códigos admitidos: {string.Join(", ", Currency.KnownCodes)}.");
    return ExitUsage;
}

var options = new ImportOptions
{
    DryRun = !apply,
    ConfirmOverwrite = confirmOverwrite,
    Currency = currency
};

var requiredCapability = apply ? ImportCapability.Apply : ImportCapability.Preview;

// Autorizador local provisional: reconoce un único llamador mientras no exista el Core de identidad.
// Cualquier otro valor de --caller queda denegado por construcción.
IImportAuthorizer authorizer = new InMemoryImportAuthorizer()
    .Grant(LocalCaller, ImportCapability.Preview, scope)
    .Grant(LocalCaller, ImportCapability.Apply, scope);

var authorization = await authorizer.AuthorizeAsync(caller, requiredCapability, scope);

if (authorization is null)
{
    Console.Error.WriteLine(
        $"Denegado: el llamador '{caller}' no tiene la capacidad {requiredCapability} en el ámbito {scope}. " +
        "No se leyó el origen ni se escribió nada.");
    return ExitDenied;
}

IPayrollRecordSource recordSource = new CsvPayrollRecordSource();
IPayrollRepository repository = new JsonFilePayrollRepository(dataPath);
var useCase = new ImportPayrollUseCase(recordSource, repository);

try
{
    var report = await useCase.ExecuteAsync(source!, authorization, options);
    ConsoleReportWriter.Write(report, Console.Out);

    if (!report.Authorized)
    {
        return ExitDenied;
    }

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
