using BPlaboral.Application;
using BPlaboral.Application.Reconciliation;
using BPlaboral.Domain.Money;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Reconciliación del lote: sumas, conteos y checksum determinista e independiente del orden.
/// </summary>
public sealed class ImportReconciliationTests
{
    private static readonly Currency Usd = ImportTestSupport.Usd;

    [Fact]
    public void SumaYConteos_ReflejanLasFilasAceptadas()
    {
        var records = new[]
        {
            ImportTestSupport.Record("11111111", monthlyIncome: 1000.50m, annualPackage: 12000m),
            ImportTestSupport.Record("22222222", monthlyIncome: 2000m, annualPackage: 24000.25m)
        };

        var reconciliation = ImportReconciliation.Create(
            ImportTestSupport.DefaultScope,
            Usd,
            records,
            blockedRows: 2,
            rejectedRows: 3);

        Assert.Equal(2, reconciliation.AcceptedRows);
        Assert.Equal(2, reconciliation.BlockedRows);
        Assert.Equal(3, reconciliation.RejectedRows);
        Assert.Equal(3000.50m, reconciliation.TotalMonthlyIncome.Amount);
        Assert.Equal(36000.25m, reconciliation.TotalAnnualPackage.Amount);
        Assert.Equal(Usd, reconciliation.Currency);
        Assert.Equal(ImportTestSupport.Tenant, reconciliation.TenantId.Value);
        Assert.Equal(ImportTestSupport.Organization, reconciliation.OrganizationId.Value);
        Assert.Equal(64, reconciliation.Checksum.Length);
        Assert.Matches("^[0-9a-f]{64}$", reconciliation.Checksum);
    }

    [Fact]
    public void MismoChecksumConDistintoOrdenDeFilas()
    {
        var ascending = new[]
        {
            ImportTestSupport.Record("11111111", 1000.50m, 12000m),
            ImportTestSupport.Record("22222222", 2000m, 24000.25m),
            ImportTestSupport.Record("33333333", 0m, 0m)
        };

        var descending = new[]
        {
            ImportTestSupport.Record("33333333", 0m, 0m),
            ImportTestSupport.Record("22222222", 2000m, 24000.25m),
            ImportTestSupport.Record("11111111", 1000.50m, 12000m)
        };

        var first = ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, ascending, 0, 0);
        var second = ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, descending, 0, 0);

        Assert.Equal(first.Checksum, second.Checksum);
        Assert.Equal(first.TotalMonthlyIncome, second.TotalMonthlyIncome);
        Assert.Equal(first.TotalAnnualPackage, second.TotalAnnualPackage);
        Assert.Equal(3000.50m, second.TotalMonthlyIncome.Amount);
    }

    [Fact]
    public void ChecksumCambiaSiCambiaUnImporte()
    {
        var original = new[]
        {
            ImportTestSupport.Record("11111111", 1000m, 12000m),
            ImportTestSupport.Record("22222222", 2000m, 24000m)
        };

        var modified = new[]
        {
            ImportTestSupport.Record("11111111", 1000m, 12000m),
            ImportTestSupport.Record("22222222", 2000m, 24000.01m)
        };

        Assert.NotEqual(
            ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, original, 0, 0).Checksum,
            ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, modified, 0, 0).Checksum);
    }

    [Fact]
    public void ChecksumIgnoraLaEscalaDeEntrada()
    {
        // 1200, 1200.0 y 1200.00 son el mismo importe: el checksum no debe cambiar por la escala.
        var a = ImportReconciliation.Create(
            ImportTestSupport.DefaultScope,
            Usd,
            [ImportTestSupport.Record("11111111", 1200m, 24000m)],
            0,
            0);

        var b = ImportReconciliation.Create(
            ImportTestSupport.DefaultScope,
            Usd,
            [ImportTestSupport.Record("11111111", 1200.00m, 24000.00m)],
            0,
            0);

        Assert.Equal(a.Checksum, b.Checksum);
    }

    [Fact]
    public void LoteVacio_TieneChecksumDeterministaYSumasCero()
    {
        var reconciliation = ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, [], 0, 0);

        Assert.Equal(0, reconciliation.AcceptedRows);
        Assert.Equal(0m, reconciliation.TotalMonthlyIncome.Amount);
        Assert.Equal(0m, reconciliation.TotalAnnualPackage.Amount);
        Assert.Equal(64, reconciliation.Checksum.Length);
        Assert.Equal(
            reconciliation.Checksum,
            ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, [], 0, 0).Checksum);
    }

    [Fact]
    public void RechazaRegistrosFueraDelAmbito()
    {
        var foreign = new PayrollRecord(
            new PayrollNaturalKey("999", "12345678", "2024-04"),
            "Persona de prueba",
            "Operaciones",
            "Analista",
            "II",
            1000m,
            12000m);

        Assert.Throws<ArgumentException>(
            () => ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, [foreign], 0, 0));
    }

    [Fact]
    public void RechazaConteosNegativos()
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, [], -1, 0));
        Assert.Throws<ArgumentOutOfRangeException>(
            () => ImportReconciliation.Create(ImportTestSupport.DefaultScope, Usd, [], 0, -1));
    }

    [Fact]
    public void LineaDelChecksum_TieneElFormatoDocumentado()
    {
        var line = ImportReconciliation.FormatLine(ImportTestSupport.Record("12345678", 1200.5m, 24000m));

        Assert.Equal("1/12345678/2024-04|1200.50|24000.00", line);
    }
}
