using BPlaboral.Application.Tenancy;

namespace BPlaboral.Application.Authorization;

/// <summary>
/// Autorización emitida por un <see cref="Ports.IImportAuthorizer"/> para una capacidad y un ámbito.
/// </summary>
/// <remarks>
/// <para><b>DECISIÓN DE DISEÑO (fail-closed por construcción):</b> el constructor es <c>internal</c>. Un
/// llamador externo no puede fabricar un permiso: la única forma de obtener un
/// <see cref="ImportAuthorization"/> es que un autorizador lo emita. Por eso
/// <see cref="ImportPayrollUseCase"/> no puede «ejecutarse sin autorización»: el parámetro es
/// obligatorio y del tipo que solo el autorizador puede crear.</para>
/// <para>La autorización transporta el ámbito. El caso de uso lo toma de aquí y no de un parámetro
/// aparte, de modo que no es posible autorizar un ámbito y ejecutar sobre otro.</para>
/// </remarks>
public sealed class ImportAuthorization
{
    internal ImportAuthorization(ImportScope scope, string callerId, ImportCapability capability)
    {
        ArgumentNullException.ThrowIfNull(scope);
        ArgumentException.ThrowIfNullOrWhiteSpace(callerId);

        Scope = scope;
        CallerId = callerId;
        Capability = capability;
    }

    /// <summary>Ámbito exacto sobre el que se concedió el permiso.</summary>
    public ImportScope Scope { get; }

    /// <summary>Llamador al que se concedió el permiso.</summary>
    public string CallerId { get; }

    /// <summary>Capacidad concedida.</summary>
    public ImportCapability Capability { get; }

    /// <summary>
    /// Indica si esta autorización cubre la capacidad exigida. La concesión es exacta: tener
    /// <c>preview</c> no habilita <c>apply</c>.
    /// </summary>
    public bool Allows(ImportCapability capability) => Capability.Equals(capability);

    public override string ToString() => $"ImportAuthorization({CallerId}, {Capability}, {Scope.TenantId}/{Scope.OrganizationId})";
}
