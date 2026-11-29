using BPlaboral.Application.Ports;

namespace BPlaboral.Application;

/// <summary>
/// Caso de uso de importación de datos históricos de nómina con etapas explícitas:
/// leer → mapear → validar → previsualizar → aplicar.
/// </summary>
/// <remarks>
/// <para><b>Paquete anual:</b> se importa literalmente. Este caso de uso no lo recalcula ni lo deriva del
/// ingreso mensual; solo lo compara con el valor existente para decidir si hace falta autorización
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
        ImportOptions? options = null,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceName);

        var effectiveOptions = options ?? new ImportOptions();

        var rows = await _source.ReadAsync(sourceName, cancellationToken).ConfigureAwait(false);

        var mapped = Map(rows);
        var validated = Validate(mapped);
        var preview = await PreviewAsync(validated, effectiveOptions, cancellationToken).ConfigureAwait(false);

        if (effectiveOptions.DryRun)
        {
            return BuildReport(sourceName, preview, ImportStage.Preview, effectiveOptions, applied: false);
        }

        var applied = await ApplyAsync(preview, cancellationToken).ConfigureAwait(false);
        return BuildReport(sourceName, applied, ImportStage.Completed, effectiveOptions, applied: true);
    }

    private static MappedBatch Map(IReadOnlyList<PayrollImportRow> rows)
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

            if (document.Length == 0)
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "DOCUMENT_REQUIRED", "Falta el documento del trabajador (clave natural)."));
            }

            if (period.Length == 0)
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "PERIOD_REQUIRED", "Falta el periodo (clave natural)."));
            }

            if (!TryParseAmount(row.MonthlyIncome, out var monthlyIncome))
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "MONTHLY_INCOME_INVALID", $"Ingreso mensual no numérico: '{row.MonthlyIncome}'."));
            }

            if (!TryParseAmount(row.AnnualPackage, out var annualPackage))
            {
                rowIssues.Add(new ImportRowIssue(row.LineNumber, ImportStage.Map, "ANNUAL_PACKAGE_INVALID", $"Paquete anual no numérico: '{row.AnnualPackage}'."));
            }

            if (rowIssues.Count > 0)
            {
                issues.AddRange(rowIssues);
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
                    HasErrors: true));
                continue;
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
                HasErrors: false));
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

        return new ValidatedBatch(candidates, issues);
    }

    private async Task<PreviewBatch> PreviewAsync(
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

            var existing = await _repository.FindAsync(candidate.Key, cancellationToken).ConfigureAwait(false);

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

    private async Task<PreviewBatch> ApplyAsync(PreviewBatch preview, CancellationToken cancellationToken)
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

            await _repository.SaveAsync(outcome.Record, cancellationToken).ConfigureAwait(false);
            outcomes.Add(outcome);
        }

        return new PreviewBatch(outcomes, preview.Issues);
    }

    private static ImportReport BuildReport(
        string sourceName,
        PreviewBatch batch,
        ImportStage stage,
        ImportOptions options,
        bool applied)
    {
        var rows = new List<ImportRowOutcome>(batch.Outcomes.Count);

        foreach (var outcome in batch.Outcomes)
        {
            rows.Add(new ImportRowOutcome(outcome.LineNumber, outcome.Decision, DescribeDecision(outcome)));
        }

        return new ImportReport(
            sourceName,
            stage,
            options.DryRun,
            applied,
            TotalRows: rows.Count,
            Created: rows.Count(row => row.Decision == ImportDecision.Create),
            Updated: rows.Count(row => row.Decision == ImportDecision.Update),
            Unchanged: rows.Count(row => row.Decision == ImportDecision.Unchanged),
            Blocked: rows.Count(row => row.Decision == ImportDecision.BlockedOverwriteNeedsConfirmation),
            Rejected: rows.Count(row => row.Decision == ImportDecision.Rejected),
            Issues: batch.Issues,
            Rows: rows);
    }

    private static string DescribeDecision(ImportCandidateOutcome outcome) => outcome.Decision switch
    {
        ImportDecision.Create => $"Se insertará {outcome.Key}.",
        ImportDecision.Update => $"Se sobrescribirá {outcome.Key} (sobrescritura autorizada).",
        ImportDecision.Unchanged => $"{outcome.Key} ya existe con los mismos datos.",
        ImportDecision.BlockedOverwriteNeedsConfirmation => $"{outcome.Key} ya existe con datos distintos; requiere --confirm-overwrite.",
        ImportDecision.Rejected => "Fila rechazada por errores de mapeo o validación.",
        _ => throw new ArgumentOutOfRangeException(nameof(outcome), outcome.Decision, "Decisión desconocida.")
    };

    /// <summary>
    /// Conversión tolerante de importes: admite separador decimal punto o coma y no acepta separadores de miles.
    /// </summary>
    private static bool TryParseAmount(string? raw, out decimal value)
    {
        value = 0m;

        if (string.IsNullOrWhiteSpace(raw))
        {
            return false;
        }

        var normalized = raw.Trim();

        if (normalized.Contains(',') && !normalized.Contains('.'))
        {
            normalized = normalized.Replace(',', '.');
        }

        return decimal.TryParse(
            normalized,
            System.Globalization.NumberStyles.AllowLeadingSign | System.Globalization.NumberStyles.AllowDecimalPoint,
            System.Globalization.CultureInfo.InvariantCulture,
            out value);
    }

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
}
