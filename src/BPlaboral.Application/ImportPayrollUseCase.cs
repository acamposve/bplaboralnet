using BPlaboral.Application.Authorization;
using BPlaboral.Application.Parsing;
using BPlaboral.Application.Ports;
using BPlaboral.Application.Reconciliation;
using BPlaboral.Application.Tenancy;

namespace BPlaboral.Application;

/// <summary>
/// Caso de uso de importación de datos históricos de nómina con etapas explícitas:
/// autorizar → leer → mapear → validar → previsualizar → aplicar.
/// </summary>
/// <remarks>
/// <para><b>Autorización fail-closed:</b> <see cref="ExecuteAsync"/> exige un
/// <see cref="ImportAuthorization"/>, un tipo que solo puede emitir un
/// <see cref="IImportAuthorizer"/> (constructor <c>internal</c>). No hay sobrecarga sin autorización.
/// El ámbito se toma de la autorización, nunca de un parámetro, para que no se pueda autorizar un
/// ámbito y ejecutar sobre otro. Una capacidad insuficiente devuelve un informe con
/// <see cref="ImportReport.Authorized"/> en <c>false</c> y etapa <see cref="ImportStage.Authorization"/>,
/// sin haber leído el origen ni tocado el repositorio.</para>
/// <para><b>Paquete anual:</b> se importa literalmente. Este caso de uso no lo recalcula ni lo deriva
/// del ingreso mensual; solo lo compara con el valor existente para decidir si hace falta autorización
/// de sobrescritura.</para>
/// <para><b>Idempotencia:</b> por clave natural (<see cref="PayrollNaturalKey"/>). Repetir la importación
/// de los mismos datos produce únicamente decisiones <see cref="ImportDecision.Unchanged"/>.</para>
/// </remarks>
public sealed class ImportPayrollUseCase
{
    private readonly IPayrollRecordSource _source;
    private readonly IPayrollRepository _repository;

    public ImportPayrollUseCase(IPayrollRecordSource source, IPayrollRepository repository)
    {
        ArgumentNullException.ThrowIfNull(source);
        ArgumentNullException.ThrowIfNull(repository);

        _source = source;
        _repository = repository;
    }

    public async Task<ImportReport> ExecuteAsync(
        string sourceName,
        ImportAuthorization authorization,
        ImportOptions options,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);
        ArgumentNullException.ThrowIfNull(authorization);
        ArgumentNullException.ThrowIfNull(options);

        var requiredCapability = options.DryRun ? ImportCapability.Preview : ImportCapability.Apply;

        // Se comprueba antes de leer: una denegación no debe consumir el origen ni tocar el almacén.
        if (!authorization.Allows(requiredCapability))
        {
            return DeniedReport(sourceName, authorization, options, requiredCapability);
        }

        var scope = authorization.Scope;

        var rows = await _source.ReadAsync(sourceName, cancellationToken).ConfigureAwait(false);

        var mapped = Map(rows, scope);
        var validated = Validate(mapped);
        var preview = await PreviewAsync(scope, validated, options, cancellationToken).ConfigureAwait(false);

        if (options.DryRun)
        {
            return BuildReport(sourceName, authorization, options, preview, ImportStage.Preview, applied: false);
        }

        var applied = await ApplyAsync(scope, preview, cancellationToken).ConfigureAwait(false);
        return BuildReport(sourceName, authorization, options, applied, ImportStage.Completed, applied: true);
    }

    private static MappedBatch Map(IReadOnlyList<PayrollImportRow> rows, ImportScope scope)
    {
        var candidates = new List<MappedCandidate>(rows.Count);
        var issues = new List<ImportRowIssue>();

        foreach (var row in rows)
        {
            var rowIssues = new List<ImportRowIssue>();

            var companyId = row.CompanyId?.Trim() ?? string.Empty;
            var document = row.EmployeeDocument?.Trim() ?? string.Empty;
            var period = row.Period?.Trim() ?? string.Empty;

            if (companyId.Length == 0)
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "COMPANY_REQUIRED", "Falta el identificador de empresa."));
            }
            else if (!scope.AllowsCompany(companyId))
            {
                // Aislamiento de ámbito: la fila se rechaza aquí, antes de cualquier lectura o escritura,
                // y nunca se persiste. El mensaje identifica la fila y el ámbito, no datos de otra empresa.
                rowIssues.Add(new ImportRowIssue(
                    row.LineNumber,
                    ImportStage.Map,
                    "COMPANY_OUT_OF_SCOPE",
                    $"La empresa '{companyId}' no pertenece al ámbito {scope.TenantId}/{scope.OrganizationId} de la importación."));
            }

            if (document.Length == 0)
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "DOCUMENT_REQUIRED", "Falta el documento del trabajador (clave natural)."));
            }

            if (period.Length == 0)
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "PERIOD_REQUIRED", "Falta el periodo (clave natural)."));
            }

            if (!StrictAmountParser.TryParse(row.MonthlyIncome, out var monthlyIncome, out var monthlyError))
            {
                rowIssues.Add(new ImportRowIssue(
                    row.LineNumber,
                    ImportStage.Map,
                    StrictAmountParser.InvalidFormatCode,
                    $"Ingreso mensual: {monthlyError}"));
            }

            if (!StrictAmountParser.TryParse(row.AnnualPackage, out var annualPackage, out var annualError))
            {
                rowIssues.Add(new ImportRowIssue(
                    row.LineNumber,
                    ImportStage.Map,
                    StrictAmountParser.InvalidFormatCode,
                    $"Paquete anual: {annualError}"));
            }

            candidates.Add(new MappedCandidate(
                row.LineNumber,
                companyId,
                document,
                row.EmployeeName,
                row.DepartmentName,
                row.JobName,
                row.Grade,
                monthlyIncome,
                annualPackage,
                period,
                HasErrors: rowIssues.Count > 0));

            issues.AddRange(rowIssues);
        }

        return new MappedBatch(candidates, issues);
    }

    private static ValidatedBatch Validate(MappedBatch mapped)
    {
        var issues = new List<ImportRowIssue>(mapped.Issues);
        var candidates = new List<ImportCandidate>(mapped.Candidates.Count);

        foreach (var candidate in mapped.Candidates)
        {
            if (candidate.HasErrors)
            {
                candidates.Add(new ImportCandidate(candidate.LineNumber, null, null));
                continue;
            }

            var rowIssues = new List<ImportRowIssue>();

            // Segunda barrera: el parser estricto ya descarta signos, pero los importes negativos siguen
            // siendo inválidos por regla de negocio y se comprueban aquí antes de construir el registro.
            if (candidate.MonthlyIncome < 0m)
            {
                rowIssues.Add(new ImportRowIssue(candidate.LineNumber, ImportStage.Validate, "MONTHLY_INCOME_NEGATIVE", "El ingreso mensual no puede ser negativo."));
            }

            if (candidate.AnnualPackage < 0m)
            {
                rowIssues.Add(new ImportRowIssue(candidate.LineNumber, ImportStage.Validate, "ANNUAL_PACKAGE_NEGATIVE", "El paquete anual no puede ser negativo."));
            }

            if (rowIssues.Count > 0)
            {
                issues.AddRange(rowIssues);
                candidates.Add(new ImportCandidate(candidate.LineNumber, null, null));
                continue;
            }

            var key = new PayrollNaturalKey(candidate.CompanyId, candidate.EmployeeDocument, candidate.Period);
            var record = new PayrollRecord(
                key,
                candidate.EmployeeName,
                candidate.DepartmentName,
                candidate.JobName,
                candidate.Grade,
                candidate.MonthlyIncome,
                candidate.AnnualPackage);

            candidates.Add(new ImportCandidate(candidate.LineNumber, record, key));
        }

        var keyCounts = candidates
            .Where(candidate => candidate.Key is not null)
            .GroupBy(candidate => candidate.Key!, PayrollNaturalKeyComparer.Instance)
            .ToDictionary(
                group => group.Key,
                group => group.Count(),
                PayrollNaturalKeyComparer.Instance);

        for (var i = 0; i < candidates.Count; i++)
        {
            var candidate = candidates[i];
            if (candidate.Key is not null && keyCounts[candidate.Key] > 1)
            {
                issues.Add(new ImportRowIssue(
                    candidate.LineNumber,
                    ImportStage.Validate,
                    "DUPLICATE_NATURAL_KEY",
                    $"La clave natural '{candidate.Key}' aparece más de una vez en el lote; ninguna ocurrencia se importa."));
                candidates[i] = new ImportCandidate(candidate.LineNumber, null, null);
            }
        }

        return new ValidatedBatch(candidates, issues);
    }

    private async Task<PreviewBatch> PreviewAsync(
        ImportScope scope,
        ValidatedBatch validated,
        ImportOptions options,
        CancellationToken cancellationToken)
    {
        var outcomes = new List<ImportCandidateOutcome>(validated.Candidates.Count);

        foreach (var candidate in validated.Candidates)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (candidate.Record is null || candidate.Key is null)
            {
                outcomes.Add(new ImportCandidateOutcome(candidate.LineNumber, null, null, ImportDecision.Rejected));
                continue;
            }

            var existing = await _repository.FindAsync(scope, candidate.Key, cancellationToken).ConfigureAwait(false);

            if (existing is null)
            {
                outcomes.Add(new ImportCandidateOutcome(candidate.LineNumber, candidate.Key, candidate.Record, ImportDecision.Create));
                continue;
            }

            if (existing.HasSameDataAs(candidate.Record))
            {
                outcomes.Add(new ImportCandidateOutcome(candidate.LineNumber, candidate.Key, candidate.Record, ImportDecision.Unchanged));
                continue;
            }

            var decision = options.ConfirmOverwrite
                ? ImportDecision.Update
                : ImportDecision.BlockedOverwriteNeedsConfirmation;

            outcomes.Add(new ImportCandidateOutcome(candidate.LineNumber, candidate.Key, candidate.Record, decision));
        }

        return new PreviewBatch(outcomes, validated.Issues);
    }

    private async Task<PreviewBatch> ApplyAsync(
        ImportScope scope,
        PreviewBatch preview,
        CancellationToken cancellationToken)
    {
        var outcomes = new List<ImportCandidateOutcome>(preview.Outcomes.Count);

        foreach (var outcome in preview.Outcomes)
        {
            cancellationToken.ThrowIfCancellationRequested();

            if (outcome.Record is null || outcome.Decision is ImportDecision.Rejected or ImportDecision.BlockedOverwriteNeedsConfirmation or ImportDecision.Unchanged)
            {
                outcomes.Add(outcome);
                continue;
            }

            await _repository.SaveAsync(scope, outcome.Record, cancellationToken).ConfigureAwait(false);
            outcomes.Add(outcome);
        }

        return new PreviewBatch(outcomes, preview.Issues);
    }

    private static ImportReport BuildReport(
        string sourceName,
        ImportAuthorization authorization,
        ImportOptions options,
        PreviewBatch batch,
        ImportStage stage,
        bool applied)
    {
        var rows = new List<ImportRowOutcome>(batch.Outcomes.Count);

        foreach (var outcome in batch.Outcomes)
        {
            rows.Add(new ImportRowOutcome(outcome.LineNumber, outcome.Decision, DescribeDecision(outcome)));
        }

        var blocked = rows.Count(row => row.Decision == ImportDecision.BlockedOverwriteNeedsConfirmation);
        var rejected = rows.Count(row => row.Decision == ImportDecision.Rejected);

        // Aceptadas: las que quedan en el destino con estos valores (crear, actualizar o sin cambios).
        var accepted = batch.Outcomes
            .Where(outcome => outcome.Record is not null && outcome.Decision is ImportDecision.Create or ImportDecision.Update or ImportDecision.Unchanged)
            .Select(outcome => outcome.Record!)
            .ToList();

        return new ImportReport(
            sourceName,
            stage,
            options.DryRun,
            applied,
            TotalRows: rows.Count,
            Created: rows.Count(row => row.Decision == ImportDecision.Create),
            Updated: rows.Count(row => row.Decision == ImportDecision.Update),
            Unchanged: rows.Count(row => row.Decision == ImportDecision.Unchanged),
            Blocked: blocked,
            Rejected: rejected,
            Issues: batch.Issues,
            Rows: rows)
        {
            Scope = authorization.Scope,
            Reconciliation = ImportReconciliation.Create(
                authorization.Scope,
                options.Currency,
                accepted,
                blocked,
                rejected),
            ErrorSummary = SummarizeIssues(batch.Issues),
            Authorized = true,
            CallerId = authorization.CallerId
        };
    }

    private static ImportReport DeniedReport(
        string sourceName,
        ImportAuthorization authorization,
        ImportOptions options,
        ImportCapability requiredCapability) =>
        new(
            sourceName,
            ImportStage.Authorization,
            options.DryRun,
            Applied: false,
            TotalRows: 0,
            Created: 0,
            Updated: 0,
            Unchanged: 0,
            Blocked: 0,
            Rejected: 0,
            Issues: [],
            Rows: [])
        {
            Scope = authorization.Scope,
            Reconciliation = null,
            ErrorSummary = [],
            Authorized = false,
            CallerId = authorization.CallerId,
            DenialReason = $"La autorización emitida no cubre la capacidad {requiredCapability} en el ámbito " +
                $"{authorization.Scope.TenantId}/{authorization.Scope.OrganizationId}. No se leyó el origen ni se escribió nada."
        };

    private static IReadOnlyList<ImportIssueSummary> SummarizeIssues(IReadOnlyList<ImportRowIssue> issues) =>
        [.. issues
            .GroupBy(issue => issue.Code, StringComparer.Ordinal)
            .Select(group => new ImportIssueSummary(group.Key, group.Count()))
            .OrderByDescending(summary => summary.Count)
            .ThenBy(summary => summary.Code, StringComparer.Ordinal)];

    private static string DescribeDecision(ImportCandidateOutcome outcome) => outcome.Decision switch
    {
        ImportDecision.Create => $"Se insertará {outcome.Key}.",
        ImportDecision.Update => $"Se sobrescribirá {outcome.Key} (sobrescritura autorizada).",
        ImportDecision.Unchanged => $"{outcome.Key} ya existe con los mismos datos.",
        ImportDecision.BlockedOverwriteNeedsConfirmation => $"{outcome.Key} ya existe con datos distintos; requiere --confirm-overwrite.",
        ImportDecision.Rejected => "Fila rechazada por errores de mapeo o validación.",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome.Decision, "Decisión desconocida.")
    };

    private sealed record MappedCandidate(
        int LineNumber,
        string CompanyId,
        string EmployeeDocument,
        string EmployeeName,
        string DepartmentName,
        string JobName,
        string Grade,
        decimal MonthlyIncome,
        decimal AnnualPackage,
        string Period,
        bool HasErrors);

    private sealed record ImportCandidate(int LineNumber, PayrollRecord? Record, PayrollNaturalKey? Key);

    private sealed record ImportCandidateOutcome(
        int LineNumber,
        PayrollNaturalKey? Key,
        PayrollRecord? Record,
        ImportDecision Decision);

    private sealed record MappedBatch(
        IReadOnlyList<MappedCandidate> Candidates,
        IReadOnlyList<ImportRowIssue> Issues);

    private sealed record ValidatedBatch(
        IReadOnlyList<ImportCandidate> Candidates,
        IReadOnlyList<ImportRowIssue> Issues);

    private sealed record PreviewBatch(
        IReadOnlyList<ImportCandidateOutcome> Outcomes,
        IReadOnlyList<ImportRowIssue> Issues);

    private sealed class PayrollNaturalKeyComparer : IEqualityComparer<PayrollNaturalKey>
    {
        public static PayrollNaturalKeyComparer Instance { get; } = new();

        public bool Equals(PayrollNaturalKey? x, PayrollNaturalKey? y) =>
            ReferenceEquals(x, y)
            || (x is not null
                && y is not null
                && string.Equals(x.CompanyId, y.CompanyId, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.EmployeeDocument, y.EmployeeDocument, StringComparison.OrdinalIgnoreCase)
                && string.Equals(x.Period, y.Period, StringComparison.OrdinalIgnoreCase));

        public int GetHashCode(PayrollNaturalKey obj) =>
            HashCode.Combine(
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.CompanyId),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.EmployeeDocument),
                StringComparer.OrdinalIgnoreCase.GetHashCode(obj.Period));
    }
}
