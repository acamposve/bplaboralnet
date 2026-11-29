using BPlaboral.Application;
using BPlaboral.Application.Adapters;
using BPlaboral.Application.Ports;

namespace BPlaboral.Domain.Tests;

public sealed class ImportPayrollUseCaseTests
{
    [Fact]
    public async Task WithoutOptions_RunsInDryRunAndWritesNothing()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync("historico.csv", cancellationToken: CancellationToken.None);

        Assert.True(report.DryRun);
        Assert.False(report.Applied);
        Assert.Equal(ImportStage.Preview, report.Stage);
        Assert.Equal(1, report.Created);
        Assert.Equal(0, repository.Count);
    }

    [Fact]
    public async Task Apply_CreatesRecords()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            new ImportOptions { DryRun = false },
            CancellationToken.None);

        Assert.True(report.Applied);
        Assert.Equal(ImportStage.Completed, report.Stage);
        Assert.Equal(1, report.Created);
        Assert.Equal(1, repository.Count);

        var saved = await repository.FindAsync(
            new PayrollNaturalKey("1", "12345678", "2024-04"),
            CancellationToken.None);

        Assert.NotNull(saved);
        Assert.Equal(24000m, saved.AnnualPackage);
        Assert.Equal(1200m, saved.MonthlyIncome);
    }

    [Fact]
    public async Task RepeatingTheSameImport_IsIdempotent()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));
        var options = new ImportOptions { DryRun = false };

        await useCase.ExecuteAsync("historico.csv", options, CancellationToken.None);
        var second = await useCase.ExecuteAsync("historico.csv", options, CancellationToken.None);

        Assert.Equal(0, second.Created);
        Assert.Equal(0, second.Updated);
        Assert.Equal(1, second.Unchanged);
        Assert.Equal(1, repository.Count);
    }

    [Fact]
    public async Task ExistingRecordWithDifferentAnnualPackage_IsBlockedWithoutConfirmation()
    {
        var existing = Record("12345678", monthlyIncome: 1200m, annualPackage: 20000m);
        var repository = new InMemoryPayrollRepository([existing]);
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            new ImportOptions { DryRun = false },
            CancellationToken.None);

        Assert.Equal(1, report.Blocked);
        Assert.Equal(0, report.Updated);

        var stored = await repository.FindAsync(existing.Key, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(20000m, stored.AnnualPackage);
    }

    [Fact]
    public async Task ConfirmOverwrite_IsTheOnlyWayToReplaceTheAnnualPackage()
    {
        var existing = Record("12345678", monthlyIncome: 1200m, annualPackage: 20000m);
        var repository = new InMemoryPayrollRepository([existing]);
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            new ImportOptions { DryRun = false, ConfirmOverwrite = true },
            CancellationToken.None);

        Assert.Equal(1, report.Updated);
        Assert.Equal(0, report.Blocked);

        var stored = await repository.FindAsync(existing.Key, CancellationToken.None);
        Assert.NotNull(stored);
        Assert.Equal(24000m, stored.AnnualPackage);
    }

    [Fact]
    public async Task MissingAnnualPackage_IsRejectedAndNeverDerivedFromMonthlyIncome()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", string.Empty));

        var report = await useCase.ExecuteAsync(
            "historico.csv",
            new ImportOptions { DryRun = false },
            CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Equal(0, repository.Count);
        Assert.Contains(report.Issues, issue => issue.Code == "ANNUAL_PACKAGE_INVALID");
    }

    [Fact]
    public async Task NonNumericMonthlyIncome_IsRejectedWithRowLevelIssue()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(7, "12345678", "mil doscientos", "24000"));

        var report = await useCase.ExecuteAsync("historico.csv", cancellationToken: CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        var issue = Assert.Single(report.Issues);
        Assert.Equal(7, issue.LineNumber);
        Assert.Equal("MONTHLY_INCOME_INVALID", issue.Code);
        Assert.Equal(ImportStage.Map, issue.Stage);
    }

    [Fact]
    public async Task MissingNaturalKeyField_IsRejected()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(3, string.Empty, "1200", "24000"));

        var report = await useCase.ExecuteAsync("historico.csv", cancellationToken: CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Contains(report.Issues, issue => issue.Code == "DOCUMENT_REQUIRED");
    }

    [Fact]
    public async Task NegativeAmounts_AreRejectedInValidationStage()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(4, "12345678", "-1200", "24000"));

        var report = await useCase.ExecuteAsync("historico.csv", cancellationToken: CancellationToken.None);

        Assert.Equal(1, report.Rejected);
        Assert.Contains(report.Issues, issue => issue.Code == "MONTHLY_INCOME_NEGATIVE" && issue.Stage == ImportStage.Validate);
    }

    [Fact]
    public async Task MixedBatch_ReportsCountsPerDecision()
    {
        var existingSame = Record("11111111", monthlyIncome: 1000m, annualPackage: 20000m);
        var existingOther = Record("22222222", monthlyIncome: 1000m, annualPackage: 20000m);
        var repository = new InMemoryPayrollRepository([existingSame, existingOther]);

        var useCase = CreateUseCase(
            repository,
            ValidRow(2, "11111111", "1000", "20000"),
            ValidRow(3, "22222222", "1000", "25000"),
            ValidRow(4, "33333333", "1000", "30000"),
            ValidRow(5, string.Empty, "1000", "30000"));

        var report = await useCase.ExecuteAsync("historico.csv", cancellationToken: CancellationToken.None);

        Assert.Equal(4, report.TotalRows);
        Assert.Equal(1, report.Unchanged);
        Assert.Equal(1, report.Blocked);
        Assert.Equal(1, report.Created);
        Assert.Equal(1, report.Rejected);
    }

    [Fact]
    public async Task Cancellation_IsRequested_Throws()
    {
        var repository = new InMemoryPayrollRepository();
        var useCase = CreateUseCase(repository, ValidRow(2, "12345678", "1200", "24000"));

        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => useCase.ExecuteAsync("historico.csv", cancellationToken: cancellation.Token));
    }

    private static ImportPayrollUseCase CreateUseCase(IPayrollRepository repository, params PayrollImportRow[] rows) =>
        new(new StubSource(rows), repository);

    private static PayrollImportRow ValidRow(int line, string document, string monthlyIncome, string annualPackage) =>
        new(
            line,
            CompanyId: "1",
            EmployeeDocument: document,
            EmployeeName: "Persona de prueba",
            DepartmentName: "Operaciones",
            JobName: "Analista",
            Grade: "II",
            MonthlyIncome: monthlyIncome,
            AnnualPackage: annualPackage,
            Period: "2024-04");

    private static PayrollRecord Record(string document, decimal monthlyIncome, decimal annualPackage) =>
        new(
            new PayrollNaturalKey("1", document, "2024-04"),
            "Persona de prueba",
            "Operaciones",
            "Analista",
            "II",
            monthlyIncome,
            annualPackage);

    private sealed class StubSource : IPayrollRecordSource
    {
        private readonly IReadOnlyList<PayrollImportRow> _rows;

        public StubSource(IReadOnlyList<PayrollImportRow> rows) => _rows = rows;

        public Task<IReadOnlyList<PayrollImportRow>> ReadAsync(string source, CancellationToken cancellationToken = default)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return Task.FromResult(_rows);
        }
    }
}
