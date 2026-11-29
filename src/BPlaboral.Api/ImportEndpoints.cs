using BPlaboral.Application;
using BPlaboral.Application.Authorization;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Money;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Api;

/// <summary>
/// Registro de ámbitos que el servidor reconoce, con la lista de empresas permitidas de cada uno.
/// </summary>
/// <remarks>
/// <b>DECISIÓN DE DISEÑO:</b> el cliente nunca aporta la lista de empresas. Envía inquilino y
/// organización; el servidor resuelve el ámbito contra este registro y verifica la autorización. Si la
/// lista de empresas viniera del cliente, el aislamiento de ámbito sería decorativo: bastaría con
/// declarar la empresa ajena como propia para importar en ella. Un ámbito desconocido se trata como
/// denegado (403) para no revelar qué inquilinos existen.
/// </remarks>
public sealed class ImportScopeRegistry
{
    private readonly List<ImportScope> _scopes = [];

    /// <summary>Ámbitos reconocidos, para configurar las concesiones del autorizador.</summary>
    public IReadOnlyCollection<ImportScope> Scopes => _scopes;

    public ImportScopeRegistry Add(string tenantId, string organizationId, params string[] companyIds)
    {
        _scopes.Add(new ImportScope(new TenantId(tenantId), new OrganizationId(organizationId), companyIds));
        return this;
    }

    /// <summary>Resuelve el ámbito solicitado; <c>false</c> si el servidor no lo reconoce.</summary>
    public bool TryResolve(string? tenantId, string? organizationId, out ImportScope scope)
    {
        if (!string.IsNullOrWhiteSpace(tenantId) && !string.IsNullOrWhiteSpace(organizationId))
        {
            var normalizedTenant = tenantId.Trim();
            var normalizedOrganization = organizationId.Trim();

            foreach (var candidate in _scopes)
            {
                if (string.Equals(candidate.TenantId.Value, normalizedTenant, StringComparison.OrdinalIgnoreCase)
                    && string.Equals(candidate.OrganizationId.Value, normalizedOrganization, StringComparison.OrdinalIgnoreCase))
                {
                    scope = candidate;
                    return true;
                }
            }
        }

        scope = null!;
        return false;
    }
}

/// <summary>
/// Configuración provisional del host de importación: ámbitos conocidos y llamadores autorizados.
/// </summary>
/// <remarks>
/// <b>SUSTITUTO PROVISIONAL.</b> Los ámbitos y los llamadores están codificados aquí porque todavía no
/// existe el Enterprise Core que los administrará (identidad, entitlements y ámbitos por contrato).
/// Cuando exista, esta configuración se reemplaza por el contrato real; ni el caso de uso ni los
/// adaptadores dependen de ella.
/// </remarks>
public static class ImportHostConfiguration
{
    /// <summary>Ámbitos de demostración: inquilino <c>acme</c>, organización <c>costos</c>, empresas 1 y 2.</summary>
    public static ImportScopeRegistry CreateScopeRegistry() =>
        new ImportScopeRegistry().Add("acme", "costos", "1", "2");

    /// <summary>
    /// Autorizador provisional: <c>svc-import-preview</c> solo previsualiza y <c>svc-import</c>
    /// previsualiza y aplica. Cualquier otro llamador queda denegado.
    /// </summary>
    public static InMemoryImportAuthorizer CreateAuthorizer(ImportScopeRegistry registry)
    {
        ArgumentNullException.ThrowIfNull(registry);

        var authorizer = new InMemoryImportAuthorizer();

        foreach (var scope in registry.Scopes)
        {
            authorizer
                .Grant("svc-import-preview", ImportCapability.Preview, scope)
                .Grant("svc-import", ImportCapability.Preview, scope)
                .Grant("svc-import", ImportCapability.Apply, scope);
        }

        return authorizer;
    }
}

/// <summary>Endpoints de importación de históricos.</summary>
public static class ImportEndpoints
{
    /// <summary>Cabecera con el identificador del llamador.</summary>
    /// <remarks>
    /// <b>MARCADOR PROVISIONAL:</b> es un identificador declarado por el cliente, sin autenticación, que
    /// solo sirve para demostrar la comprobación de autorización en el servidor. Se sustituirá por la
    /// identidad real del token cuando exista el Enterprise Core. Nunca se usa el cuerpo de la petición
    /// para decidir quién llama, y sin esta cabecera la petición se deniega.
    /// </remarks>
    public const string CallerHeader = "X-Caller-Id";

    public static IEndpointRouteBuilder MapImportEndpoints(this IEndpointRouteBuilder app)
    {
        ArgumentNullException.ThrowIfNull(app);

        app.MapPost(
            "/api/imports/preview",
            (HttpContext context, ImportRequest request, ImportRepositoryHolder holder, ImportScopeRegistry registry, InMemoryImportAuthorizer authorizer) =>
                HandleAsync(context, request, holder, registry, authorizer, dryRun: true));

        app.MapPost(
            "/api/imports/apply",
            (HttpContext context, ImportRequest request, ImportRepositoryHolder holder, ImportScopeRegistry registry, InMemoryImportAuthorizer authorizer) =>
                HandleAsync(context, request, holder, registry, authorizer, dryRun: false));

        return app;
    }

    private static async Task<IResult> HandleAsync(
        HttpContext context,
        ImportRequest request,
        ImportRepositoryHolder holder,
        ImportScopeRegistry registry,
        InMemoryImportAuthorizer authorizer,
        bool dryRun)
    {
        // 1. Llamador. Sin cabecera no hay autorización posible: fail-closed.
        var callerId = context.Request.Headers[CallerHeader].ToString();
        if (string.IsNullOrWhiteSpace(callerId))
        {
            return Forbidden();
        }

        // 2. Ámbito resuelto por el servidor, nunca por el cliente.
        if (!registry.TryResolve(request.TenantId, request.OrganizationId, out var scope))
        {
            return Forbidden();
        }

        // 3. Autorización del llamador antes de validar el lote y, por supuesto, antes de leer o escribir.
        var capability = dryRun ? ImportCapability.Preview : ImportCapability.Apply;
        var authorization = await authorizer
            .AuthorizeAsync(callerId, capability, scope, context.RequestAborted)
            .ConfigureAwait(false);

        if (authorization is null)
        {
            return Forbidden();
        }

        if (!Currency.TryCreate(request.Currency, out var currency))
        {
            return Problem(
                $"Moneda inválida '{request.Currency}'. Códigos admitidos: {string.Join(", ", Currency.KnownCodes)}.");
        }

        if (request.Rows is null || request.Rows.Count == 0)
        {
            return Problem("Se requiere al menos una fila en rows.");
        }

        var rows = request.Rows
            .Select((row, index) => new PayrollImportRow(
                index + 2,
                row.CompanyId,
                row.EmployeeDocument,
                row.EmployeeName,
                row.DepartmentName,
                row.JobName,
                row.Grade,
                row.MonthlyIncome,
                row.AnnualPackage,
                row.Period))
            .ToList();

        var options = new ImportOptions
        {
            DryRun = dryRun,
            ConfirmOverwrite = request.ConfirmOverwrite ?? false,
            Currency = currency
        };

        var useCase = new ImportPayrollUseCase(new StaticPayrollRecordSource(rows), holder.Repository);
        var report = await useCase
            .ExecuteAsync(dryRun ? "api-preview" : "api-apply", authorization, options, context.RequestAborted)
            .ConfigureAwait(false);

        if (!report.Authorized)
        {
            return Forbidden();
        }

        return Results.Ok(new ImportResponse(
            report.CallerId ?? string.Empty,
            report.Scope!.TenantId.Value,
            report.Scope.OrganizationId.Value,
            report.Stage.ToString(),
            report.DryRun,
            report.Applied,
            report.TotalRows,
            report.Created,
            report.Updated,
            report.Unchanged,
            report.Blocked,
            report.Rejected,
            report.Reconciliation is { } reconciliation
                ? new ImportReconciliationResponse(
                    reconciliation.Currency.Code,
                    reconciliation.AcceptedRows,
                    reconciliation.BlockedRows,
                    reconciliation.RejectedRows,
                    reconciliation.TotalMonthlyIncome.Amount,
                    reconciliation.TotalAnnualPackage.Amount,
                    reconciliation.Checksum)
                : null,
            [.. report.ErrorSummary.Select(summary => new ImportErrorCountResponse(summary.Code, summary.Count))],
            [.. report.Issues.Select(issue => $"línea {issue.LineNumber} [{issue.Stage}] {issue.Code}: {issue.Message}")]));
    }

    /// <summary>
    /// Denegación uniforme. No incluye llamador, ámbito, capacidad ni motivo: el cliente no debe poder
    /// distinguir entre «no existe el ámbito», «no existe el llamador» y «no tiene la capacidad».
    /// </summary>
    private static IResult Forbidden() =>
        Results.Problem(
            detail: "La solicitud no está autorizada para esta operación.",
            statusCode: StatusCodes.Status403Forbidden,
            title: "No autorizado");

    private static IResult Problem(string message) =>
        Results.Problem(detail: message, statusCode: StatusCodes.Status400BadRequest, title: "Solicitud inválida");
}
