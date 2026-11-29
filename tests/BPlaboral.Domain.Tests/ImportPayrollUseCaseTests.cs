using BPlaboral.Application;
using BPlaboral.Application.Authorization;
using BPlaboral.Application.Tenancy;

namespace BPlaboral.Domain.Tests;

public sealed class ImportPayrollUseCaseTests
{
    [Fact]
    public async Task DefaultOptions_RunInDryRunAndWriteNothing()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Preview(),
            CancellationToken.None);

        Assert.True(report.DryRun);
        Assert.False(report.Applied);
        Assert.True(report.Authorized);
        Assert.Equal(ImportStage.Preview, report.Stage);
        Assert.Equal(1, report.Created);
        Assert.Equal(0, repository.Writes);
        Assert.Equal(0, repository.Count(ImportTestSupport.DefaultScope));
    }

    [Fact]
    public async Task Apply_CreatesRecordsInsideTheScope()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(),
            CancellationToken.None);

        Assert.True(report.Applied);
        Assert.Equal(ImportStage.Completed, report.Stage);
        Assert.Equal(1, report.Created);
        Assert.Equal(1, repository.Writes);
        Assert.Equal(1, repository.Count(ImportTestSupport.DefaultScope));

        var saved = await repository.FindStoredAsync(
            ImportTestSupport.DefaultScope,
            new PayrollNaturalKey("1", "12345678", "2024-04"));

        Assert.NotNull(saved);
        Assert.Equal(24000m, saved.AnnualPackage);
        Assert.Equal(1200m, saved.MonthlyIncome);
    }

    [Fact]
    public async Task RepeatingTheSameImport_IsIdempotent()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));
        var authorization = await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope);
        var options = ImportTestSupport.Apply();

        var first = await useCase.ExecuteAsync("historico.csv", authorization, options, CancellationToken.None);
        var second = await useCase.ExecuteAsync("historico.csv", authorization, options, CancellationToken.None);

        Assert.Equal(1, first.Created);
        Assert.Equal(0, second.Created);
        Assert.Equal(0, second.Updated);
        Assert.Equal(1, second.Unchanged);
        Assert.Equal(1, repository.Writes);
        Assert.Equal(1, repository.Count(ImportTestSupport.DefaultScope));

        // Reimportar no cambia la reconciliación: mismas sumas y mismo checksum.
        Assert.NotNull(first.Reconciliation);
        Assert.NotNull(second.Reconciliation);
        Assert.Equal(first.Reconciliation.Checksum, second.Reconciliation.Checksum);
        Assert.Equal(first.Reconciliation.TotalAnnualPackage.Amount, second.Reconciliation.TotalAnnualPackage.Amount);
    }

    [Fact]
    public async Task ExistingRecordWithDifferentAnnualPackage_IsBlockedWithoutConfirmation()
    {
        var repository = new CountingPayrollRepository(
            ImportTestSupport.DefaultScope,
            ImportTestSupport.Record("12345678", monthlyIncome: 1200m, annualPackage: 20000m));

        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(),
            CancellationToken.None);

        Assert.Equal(1, report.Blocked);
        Assert.Equal(0, report.Updated);
        Assert.Equal(0, repository.Writes);
        Assert.NotNull(report.Reconciliation);
        Assert.Equal(1, report.Reconciliation.BlockedRows);
        Assert.Equal(0m, report.Reconciliation.TotalAnnualPackage.Amount);

        var stored = await repository.FindStoredAsync(
            ImportTestSupport.DefaultScope,
            new PayrollNaturalKey("1", "12345678", "2024-04"));

        Assert.NotNull(stored);
        Assert.Equal(20000m, stored.AnnualPackage);
    }

    [Fact]
    public async Task ConfirmOverwrite_IsTheOnlyWayToReplaceTheAnnualPackage()
    {
        var repository = new CountingPayrollRepository(
            ImportTestSupport.DefaultScope,
            ImportTestSupport.Record("12345678", monthlyIncome: 1200m, annualPackage: 20000m));

        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(confirmOverwrite: true),
            CancellationToken.None);

        Assert.Equal(1, report.Updated);
        Assert.Equal(0, report.Blocked);
        Assert.Equal(1, repository.Writes);

        var stored = await repository.FindStoredAsync(
            ImportTestSupport.DefaultScope,
            new PayrollNaturalKey("1", "12345678", "2024-04"));

        Assert.NotNull(stored);
        Assert.Equal(24000m, stored.AnnualPackage);
    }

    [Fact]
    public async Task MissingAnnualPackage_IsRejectedAndNeverDerivedFromMonthlyIncome()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", string.Empty));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Equal(0, repository.Writes);
        Assert.Contains(report.Issues, issue => issue.Code == "AMOUNT_FORMAT_INVALID" && issue.Message.StartsWith("Paquete anual", StringComparison.Ordinal));
    }

    [Fact]
    public async Task NonNumericMonthlyIncome_IsRejectedWithRowLevelIssue()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(7, "12345678", "mil doscientos", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Preview(),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(7, issue.LineNumber);
        Assert.Equal("AMOUNT_FORMAT_INVALID", issue.Code);
        Assert.Equal(ImportStage.Map, issue.Stage);
        Assert.Contains("mil doscientos", issue.Message, StringComparison.Ordinal);
    }

    /// <summary>
    /// Regresión del riesgo documentado: antes <c>"1.234"</c> se interpretaba como 1,234 (mil veces
    /// menor) y la fila se escribía. Ahora se rechaza en la etapa de mapeo y el valor crudo queda
    /// trazado en el mensaje.
    /// </summary>
    [Theory]
    [InlineData("1.234")]
    [InlineData("1,234")]
    [InlineData("1.234,56")]
    [InlineData("1 234")]
    [InlineData("12.345")]
    public async Task AmbiguousAmountFormats_AreRejectedAndNeverPersisted(string ambiguousAmount)
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(5, "12345678", ambiguousAmount, "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Equal(0, report.Created);
        Assert.Equal(0, repository.Writes);
        Assert.Equal(0, repository.Count(ImportTestSupport.DefaultScope));

        var issue = Assert.Single(report.Issues);
        Assert.Equal("AMOUNT_FORMAT_INVALID", issue.Code);
        Assert.Contains($"'{ambiguousAmount}'", issue.Message, StringComparison.Ordinal);
    }

    [Fact]
    public async Task NegativeAmounts_AreRejectedAsInvalidFormat()
    {
        // El parser estricto no admite signos, así que el rechazo ocurre en el mapeo y no llega a la
        // etapa de validación. El resultado para el operador es el mismo: la fila no se escribe.
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(4, "12345678", "-1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Preview(),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Contains(report.Issues, issue => issue.Code == "AMOUNT_FORMAT_INVALID" && issue.Stage == ImportStage.Map);
        Assert.Equal(0, repository.Writes);
    }

    [Fact]
    public async Task MissingNaturalKeyField_IsRejected()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(3, string.Empty, "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Preview(),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Contains(report.Issues, issue => issue.Code == "DOCUMENT_REQUIRED");
    }

    [Fact]
    public async Task DuplicateNaturalKey_IsRejectedForAllOccurrences()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(
            repository,
            ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"),
            ImportTestSupport.ValidRow(3, "12345678", "1300", "25000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(confirmOverwrite: true),
            CancellationToken.None);

        Assert.Equal(2, report.Rejected);
        Assert.Equal(0, report.Created);
        Assert.Equal(0, report.Updated);
        Assert.Equal(0, repository.Writes);
        Assert.All(report.Issues, issue =>
        {
            Assert.Equal("DUPLICATE_NATURAL_KEY", issue.Code);
            Assert.Equal(ImportStage.Validate, issue.Stage);
        });
    }

    [Fact]
    public async Task MixedBatch_ReportsCountsPerDecision()
    {
        var repository = new CountingPayrollRepository(
            ImportTestSupport.DefaultScope,
            ImportTestSupport.Record("11111111", monthlyIncome: 1000m, annualPackage: 20000m),
            ImportTestSupport.Record("22222222", monthlyIncome: 1000m, annualPackage: 20000m));

        var useCase = CreateUseCase(
            repository,
            ImportTestSupport.ValidRow(2, "11111111", "1000", "20000"),
            ImportTestSupport.ValidRow(3, "22222222", "1000", "25000"),
            ImportTestSupport.ValidRow(4, "33333333", "1000", "30000"),
            ImportTestSupport.ValidRow(5, string.Empty, "1000", "30000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Preview(),
            CancellationToken.None);

        Assert.Equal(4, report.TotalRows);
        Assert.Equal(1, report.Unchanged);
        Assert.Equal(1, report.Blocked);
        Assert.Equal(1, report.Created);
        Assert.Equal(1, report.Rejected);

        // Aceptadas = crear + sin cambios = 2; la bloqueada y la rechazada no cuentan como aceptadas.
        var reconciliation = Assert.IsType<BPlaboral.Application.Reconciliation.ImportReconciliation>(report.Reconciliation);
        Assert.Equal(2, reconciliation.AcceptedRows);
        Assert.Equal(1, reconciliation.BlockedRows);
        Assert.Equal(1, reconciliation.RejectedRows);
    }

    [Fact]
    public async Task CompanyOutOfScope_IsRejectedAndNothingIsReadOrWritten()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(
            repository,
            ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"),
            ImportTestSupport.ValidRow(3, "87654321", "1500", "30000", companyId: "999"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            await ImportTestSupport.ApplyAuthorizationAsync(ImportTestSupport.DefaultScope),
            ImportTestSupport.Apply(confirmOverwrite: true),
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Equal(1, report.Created);

        var issue = Assert.Single(report.Issues);
        Assert.Equal("COMPANY_OUT_OF_SCOPE", issue.Code);
        Assert.Equal(ImportStage.Map, issue.Stage);
        Assert.Equal(3, issue.LineNumber);
        Assert.Contains("999", issue.Message, StringComparison.Ordinal);

        // La fila ajena no se consulta ni se escribe: solo se lee la clave de la fila admitida.
        Assert.Equal(1, repository.Reads);
        Assert.Equal(1, repository.Writes);
        Assert.Equal(1, repository.Count(ImportTestSupport.DefaultScope));
    }

    [Fact]
    public async Task WithoutAuthorization_ThrowsAndTouchesNothing()
    {
        var source = new StubPayrollRecordSource(ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = new ImportPayrollUseCase(source, repository);

        await Assert.ThrowsAsync<ArgumentNullException>(
            () => useCase.ExecuteAsync("historico.csv", null!, ImportTestSupport.Apply(), CancellationToken.None));

        Assert.Equal(0, source.Reads);
        Assert.Equal(0, repository.Writes);
        Assert.Equal(0, repository.Reads);
    }

    [Fact]
    public async Task PreviewOnlyAuthorization_CannotApply()
    {
        var source = new StubPayrollRecordSource(ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = new ImportPayrollUseCase(source, repository);
        var authorization = await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope);

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            authorization,
            ImportTestSupport.Apply(),
            CancellationToken.None);

        Assert.False(report.Authorized);
        Assert.Equal(ImportStage.Authorization, report.Stage);
        Assert.NotNull(report.DenialReason);
        Assert.Contains("payroll.import.apply", report.DenialReason, StringComparison.Ordinal);
        Assert.Null(report.Reconciliation);

        // Nada se leyó ni se escribió: la denegación detiene el proceso en la primera etapa.
        Assert.Equal(0, source.Reads);
        Assert.Equal(0, repository.Reads);
        Assert.Equal(0, repository.Writes);
    }

    [Fact]
    public async Task Reconciliation_IsIndependentOfRowOrder()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var authorization = await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope);
        var options = ImportTestSupport.Preview();

        var ascending = CreateUseCase(
            repository,
            ImportTestSupport.ValidRow(2, "11111111", "1000", "20000"),
            ImportTestSupport.ValidRow(3, "22222222", "1500.50", "30000"));

        var descending = CreateUseCase(
            repository,
            ImportTestSupport.ValidRow(2, "22222222", "1500.50", "30000"),
            ImportTestSupport.ValidRow(3, "11111111", "1000", "20000"));

        var first = await ascending.ExecuteAsync("historico.csv", authorization, options, CancellationToken.None);
        var second = await descending.ExecuteAsync("historico.csv", authorization, options, CancellationToken.None);

        Assert.NotNull(first.Reconciliation);
        Assert.NotNull(second.Reconciliation);
        Assert.Equal(first.Reconciliation.Checksum, second.Reconciliation.Checksum);
        Assert.Equal(first.Reconciliation.TotalMonthlyIncome.Amount, second.Reconciliation.TotalMonthlyIncome.Amount);
        Assert.Equal(first.Reconciliation.TotalAnnualPackage.Amount, second.Reconciliation.TotalAnnualPackage.Amount);
        Assert.Equal(2500.50m, first.Reconciliation.TotalMonthlyIncome.Amount);
        Assert.Equal(50000m, first.Reconciliation.TotalAnnualPackage.Amount);
    }

    [Fact]
    public async Task Cancellation_IsRequested_Throws()
    {
        var repository = new CountingPayrollRepository(ImportTestSupport.DefaultScope);
        var useCase = CreateUseCase(repository, ImportTestSupport.ValidRow(2, "12345678", "1200", "24000"));
        var authorization = await ImportTestSupport.PreviewAuthorizationAsync(ImportTestSupport.DefaultScope);

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync("historico.csv", authorization, ImportTestSupport.Preview(), cancellation.Token));
    }

    private static ImportPayrollUseCase CreateUseCase(
        CountingPayrollRepository repository,
        params PayrollImportRow[] rows) =>
        new(new StubPayrollRecordSource(rows), repository);
}
