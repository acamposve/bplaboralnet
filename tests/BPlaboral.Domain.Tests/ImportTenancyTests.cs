using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Domain.Tests;

/// <summary>Validación de los identificadores de tenencia y del ámbito de importación.</summary>
public sealed class ImportTenancyTests
{
    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("acme corp")]
    [InlineData(" acme")]
    [InlineData("acme ")]
    [InlineData("\tacme")]
    public void TenantId_RechazaVacioYEspacios(string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => new TenantId(value));
    }

    [Theory]
    [InlineData("")]
    [InlineData(" ")]
    [InlineData("costos oeste")]
    [InlineData(" costos")]
    public void OrganizationId_RechazaVacioYEspacios(string value)
    {
        Assert.ThrowsAny<ArgumentException>(() => new OrganizationId(value));
    }

    [Fact]
    public void Identificadores_Validos_ExponenValorYTexto()
    {
        var tenant = new TenantId("acme");
        var organization = new OrganizationId("costos");

        Assert.Equal("acme", tenant.Value);
        Assert.Equal("acme", tenant.ToString());
        Assert.Equal("costos", organization.Value);
        Assert.Equal("costos", organization.ToString());
        Assert.NotEqual(tenant, new TenantId("otro"));
    }

    [Fact]
    public void ImportScope_RechazaListaDeEmpresasVacia()
    {
        Assert.Throws<ArgumentException>(() => new ImportScope(
            new TenantId("acme"),
            new OrganizationId("costos"),
            []));
    }

    [Fact]
    public void ImportScope_RechazaIdentificadoresDeEmpresaVacios()
    {
        Assert.Throws<ArgumentException>(() => new ImportScope(
            new TenantId("acme"),
            new OrganizationId("costos"),
            ["1", " "]));
    }

    [Fact]
    public void ImportScope_ComparaEmpresasSinDistinguirMayusculas()
    {
        var scope = ImportTestSupport.Scope("ABC", "2");

        Assert.True(scope.AllowsCompany("abc"));
        Assert.True(scope.AllowsCompany(" 2 "));
        Assert.False(scope.AllowsCompany("3"));
        Assert.False(scope.AllowsCompany(null));
        Assert.False(scope.AllowsCompany(" "));
    }

    [Fact]
    public void ImportScope_TieneIgualdadDeValor()
    {
        var left = ImportTestSupport.Scope("1", "2");
        var right = ImportTestSupport.Scope("2", "1");

        Assert.Equal(left, right);
        Assert.Equal(left.GetHashCode(), right.GetHashCode());
        Assert.NotEqual(left, ImportTestSupport.Scope("1"));
        Assert.NotEqual(left, new ImportScope(new TenantId("otro"), new OrganizationId("costos"), ["1", "2"]));
    }

    [Fact]
    public async Task Repositorio_RechazaClavesFueraDelAmbito()
    {
        var scope = ImportTestSupport.Scope("1");
        var repository = new BPlaboral.Application.Adapters.InMemoryPayrollRepository();

        var foreignKey = new BPlaboral.Application.PayrollNaturalKey("999", "12345678", "2024-04");

        await Assert.ThrowsAsync<ArgumentException>(() => repository.FindAsync(scope, foreignKey));
        await Assert.ThrowsAsync<ArgumentException>(() => repository.SaveAsync(
            scope,
            ImportTestSupport.Record("12345678", 1000m, 12000m, companyId: "999")));
        Assert.Equal(0, repository.Count(scope));
    }

    [Fact]
    public async Task Repositorio_AislaPorInquilinoYOrganizacion()
    {
        var scope = ImportTestSupport.Scope("1");
        var otherOrganization = new ImportScope(new TenantId("acme"), new OrganizationId("comercial"), ["1"]);

        var repository = new BPlaboral.Application.Adapters.InMemoryPayrollRepository(
            scope,
            [ImportTestSupport.Record("12345678", 1000m, 12000m)]);

        var key = new BPlaboral.Application.PayrollNaturalKey("1", "12345678", "2024-04");

        Assert.NotNull(await repository.FindAsync(scope, key));
        Assert.Null(await repository.FindAsync(otherOrganization, key));
    }
}
