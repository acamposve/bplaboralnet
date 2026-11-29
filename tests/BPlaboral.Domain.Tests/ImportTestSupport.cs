using BPlaboral.Application;
using BPlaboral.Application.Adapters;
using BPlaboral.Application.Authorization;
using BPlaboral.Application.Ports;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Money;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Piezas compartidas por las pruebas de importación: ámbito por defecto, autorizaciones legítimas
/// (emitidas por el autorizador, nunca fabricadas) y dobles que cuentan lecturas y escrituras.
/// </summary>
internal static class ImportTestSupport
{
    internal const string Tenant = "acme";
    internal const string Organization = "costos";

    internal static Currency Usd { get; } = new("USD");

    /// <summary>Ámbito por defecto: una sola empresa (la 1).</summary>
    internal static ImportScope DefaultScope => Scope("1");

    internal static ImportScope Scope(params string[] companyIds) =>
        new(new TenantId(Tenant), new OrganizationId(Organization), companyIds.Length == 0 ? ["1"] : companyIds);

    internal static ImportOptions Preview() => new() { DryRun = true, Currency = Usd };

    internal static ImportOptions Apply(bool confirmOverwrite = false) =>
        new() { DryRun = false, ConfirmOverwrite = confirmOverwrite, Currency = Usd };

    /// <summary>Obtiene una autorización pasando por el autorizador (única vía legítima).</summary>
    internal static async Task<ImportAuthorization> AuthorizeAsync(
        ImportScope scope,
        ImportCapability capability,
        string callerId = "pruebas")
    {
        var authorizer = new InMemoryImportAuthorizer().Grant(callerId, capability, scope);

        var authorization = await authorizer.AuthorizeAsync(callerId, capability, scope);

        return authorization
            ?? throw new InvalidOperationException("El autorizador de pruebas no emitió la autorización esperada.");
    }

    internal static Task<ImportAuthorization> PreviewAuthorizationAsync(ImportScope scope) =>
        AuthorizeAsync(scope, ImportCapability.Preview);

    internal static Task<ImportAuthorization> ApplyAuthorizationAsync(ImportScope scope) =>
        AuthorizeAsync(scope, ImportCapability.Apply);

    internal static PayrollImportRow ValidRow(
        int line,
        string document,
        string monthlyIncome,
        string annualPackage,
        string companyId = "1") =>
        new(
            line,
            CompanyId: companyId,
            EmployeeDocument: document,
            EmployeeName: "Persona de prueba",
            DepartmentName: "Operaciones",
            JobName: "Analista",
            Grade: "II",
            MonthlyIncome: monthlyIncome,
            AnnualPackage: annualPackage,
            Period: "2024-04");

    internal static PayrollRecord Record(
        string document,
        decimal monthlyIncome,
        decimal annualPackage,
        string companyId = "1") =>
        new(
            new PayrollNaturalKey(companyId, document, "2024-04"),
            "Persona de prueba",
            "Operaciones",
            "Analista",
            "II",
            monthlyIncome,
            annualPackage);
}

/// <summary>Origen de filas en memoria que cuenta cuántas veces se lee.</summary>
internal sealed class StubPayrollRecordSource : IPayrollRecordSource
{
    private readonly IReadOnlyList<PayrollImportRow> _rows;

    public StubPayrollRecordSource(params PayrollImportRow[] rows) => _rows = rows;

    public int Reads { get; private set; }

    public Task<IReadOnlyList<PayrollImportRow>> ReadAsync(string source, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Reads++;
        return Task.FromResult(_rows);
    }
}

/// <summary>
/// Repositorio que delega en <see cref="InMemoryPayrollRepository"/> y cuenta lecturas y escrituras,
/// para poder afirmar que una ejecución denegada o fuera de ámbito no tocó el almacén.
/// </summary>
internal sealed class CountingPayrollRepository : IPayrollRepository
{
    private readonly InMemoryPayrollRepository _inner;

    public CountingPayrollRepository(ImportScope seedScope, params PayrollRecord[] seed)
        => _inner = new InMemoryPayrollRepository(seedScope, seed);

    public int Reads { get; private set; }

    public int Writes { get; private set; }

    public Task<PayrollRecord?> FindAsync(
        ImportScope scope,
        PayrollNaturalKey key,
        CancellationToken cancellationToken = default)
    {
        Reads++;
        return _inner.FindAsync(scope, key, cancellationToken);
    }

    public Task SaveAsync(ImportScope scope, PayrollRecord record, CancellationToken cancellationToken = default)
    {
        Writes++;
        return _inner.SaveAsync(scope, record, cancellationToken);
    }

    public int Count(ImportScope scope) => _inner.Count(scope);

    public Task<PayrollRecord?> FindStoredAsync(ImportScope scope, PayrollNaturalKey key) =>
        _inner.FindAsync(scope, key);
}
