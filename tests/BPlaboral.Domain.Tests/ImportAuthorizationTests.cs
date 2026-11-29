using System.Reflection;
using BPlaboral.Application.Authorization;
using BPlaboral.Application.Ports;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Autorización local fail-closed: solo el autorizador emite permisos, y toda ausencia de concesión
/// (llamador, capacidad o ámbito) se deniega.
/// </summary>
public sealed class ImportAuthorizationTests
{
    private const string Caller = "svc-import";

    [Fact]
    public async Task Autorizador_ConcedeLaCapacidadEnElAmbitoExacto()
    {
        var scope = ImportTestSupport.DefaultScope;
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer()
            .Grant(Caller, ImportCapability.Preview, scope)
            .Grant(Caller, ImportCapability.Apply, scope);

        var preview = await authorizer.AuthorizeAsync(Caller, ImportCapability.Preview, scope);
        var apply = await authorizer.AuthorizeAsync(Caller, ImportCapability.Apply, scope);

        Assert.NotNull(preview);
        Assert.NotNull(apply);
        Assert.Equal(Caller, apply.CallerId);
        Assert.Equal(scope, apply.Scope);
        Assert.True(apply.Allows(ImportCapability.Apply));
        Assert.False(apply.Allows(ImportCapability.Preview));
        Assert.Equal("payroll.import.apply", apply.Capability.Value);
        Assert.Equal("payroll.import.preview", ImportCapability.Preview.Value);
    }

    [Fact]
    public async Task Autorizador_DeniegaSinLlamador()
    {
        var scope = ImportTestSupport.DefaultScope;
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer().Grant(Caller, ImportCapability.Preview, scope);

        Assert.Null(await authorizer.AuthorizeAsync(null, ImportCapability.Preview, scope));
        Assert.Null(await authorizer.AuthorizeAsync(string.Empty, ImportCapability.Preview, scope));
        Assert.Null(await authorizer.AuthorizeAsync("   ", ImportCapability.Preview, scope));
    }

    [Fact]
    public async Task Autorizador_DeniegaLlamadorDesconocido()
    {
        var scope = ImportTestSupport.DefaultScope;
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer().Grant(Caller, ImportCapability.Preview, scope);

        Assert.Null(await authorizer.AuthorizeAsync("otro-servicio", ImportCapability.Preview, scope));
    }

    [Fact]
    public async Task Autorizador_DeniegaAmbitoAjeno()
    {
        var granted = ImportTestSupport.Scope("1");
        var requested = ImportTestSupport.Scope("2");
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer().Grant(Caller, ImportCapability.Preview, granted);

        Assert.Null(await authorizer.AuthorizeAsync(Caller, ImportCapability.Preview, requested));
        Assert.Null(await authorizer.AuthorizeAsync(
            Caller,
            ImportCapability.Preview,
            new BPlaboral.Application.Tenancy.ImportScope(
                new BPlaboral.Domain.Tenancy.TenantId("otro"),
                new BPlaboral.Domain.Tenancy.OrganizationId("costos"),
                ["1"])));
    }

    [Fact]
    public async Task Autorizador_DeniegaCapacidadNoConcedida()
    {
        var scope = ImportTestSupport.DefaultScope;
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer().Grant(Caller, ImportCapability.Preview, scope);

        Assert.NotNull(await authorizer.AuthorizeAsync(Caller, ImportCapability.Preview, scope));
        Assert.Null(await authorizer.AuthorizeAsync(Caller, ImportCapability.Apply, scope));
    }

    [Fact]
    public async Task Autorizador_DeniegaCapacidadNoInicializada()
    {
        var scope = ImportTestSupport.DefaultScope;
        IImportAuthorizer authorizer = new InMemoryImportAuthorizer().Grant(Caller, ImportCapability.Preview, scope);

        Assert.Null(await authorizer.AuthorizeAsync(Caller, default, scope));
    }

    /// <summary>
    /// La marca de «permitido» no se puede fabricar desde fuera: el tipo es sellado y no expone
    /// constructores, métodos ni miembros estáticos públicos que devuelvan una autorización.
    /// </summary>
    [Fact]
    public void ImportAuthorization_NoSePuedeFabricarDesdeFuera()
    {
        var type = typeof(ImportAuthorization);

        Assert.True(type.IsSealed);
        Assert.Empty(type.GetConstructors(BindingFlags.Public | BindingFlags.Instance));
        Assert.DoesNotContain(
            type.GetMethods(BindingFlags.Public | BindingFlags.Static),
            method => method.ReturnType == type);
        Assert.DoesNotContain(
            type.GetFields(BindingFlags.Public | BindingFlags.Static),
            field => field.FieldType == type);
        Assert.DoesNotContain(
            type.GetProperties(BindingFlags.Public | BindingFlags.Static),
            property => property.PropertyType == type);

        // El constructor existe, pero solo es visible dentro del ensamblado del autorizador.
        var constructor = Assert.Single(type.GetConstructors(BindingFlags.NonPublic | BindingFlags.Instance));
        Assert.True(constructor.IsAssembly);
        Assert.Equal(typeof(BPlaboral.Application.Authorization.ImportAuthorization).Assembly, typeof(InMemoryImportAuthorizer).Assembly);
    }
}
