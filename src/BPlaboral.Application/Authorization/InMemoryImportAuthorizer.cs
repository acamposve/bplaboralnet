using BPlaboral.Application.Ports;
using BPlaboral.Application.Tenancy;

namespace BPlaboral.Application.Authorization;

/// <summary>
/// Autorizador local en memoria: configuración explícita de qué llamador tiene qué capacidad y en qué
/// ámbito.
/// </summary>
/// <remarks>
/// <para><b>SUSTITUTO PROVISIONAL.</b> Esto no es el modelo de identidad del producto. Mientras no
/// exista el Enterprise Core (identidad, entitlements y ámbitos por contrato), esta clase permite
/// ejercitar el flujo fail-closed con una lista de concesiones cargada al arrancar. Cuando exista el
/// contrato real, se implementa otro <see cref="IImportAuthorizer"/> y esta clase se retira; el resto
/// del flujo no cambia porque nadie depende de su tipo concreto.</para>
/// <para><b>Fail-closed:</b> sin concesión explícita que coincida en llamador (ordinal, sin distinguir
/// mayúsculas), capacidad y ámbito (igualdad de valor, incluidas las empresas permitidas) la respuesta
/// es <c>null</c>, es decir, denegado.</para>
/// </remarks>
public sealed class InMemoryImportAuthorizer : IImportAuthorizer
{
    private readonly List<GrantEntry> _grants = [];

    /// <summary>Concede una capacidad a un llamador en un ámbito concreto.</summary>
    public InMemoryImportAuthorizer Grant(string callerId, ImportCapability capability, ImportScope scope)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(callerId);
        ArgumentNullException.ThrowIfNull(scope);

        // Se materializa el nombre para reventar aquí si la capacidad es default(ImportCapability).
        _ = capability.Value;

        _grants.Add(new GrantEntry(callerId.Trim(), capability, scope));
        return this;
    }

    public Task<ImportAuthorization?> AuthorizeAsync(
        string? callerId,
        ImportCapability capability,
        ImportScope scope,
        CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        if (string.IsNullOrWhiteSpace(callerId) || scope is null)
        {
            return Task.FromResult<ImportAuthorization?>(null);
        }

        var normalizedCaller = callerId.Trim();

        foreach (var grant in _grants)
        {
            if (grant.Capability.Equals(capability)
                && string.Equals(grant.CallerId, normalizedCaller, StringComparison.OrdinalIgnoreCase)
                && grant.Scope.Equals(scope))
            {
                return Task.FromResult<ImportAuthorization?>(
                    new ImportAuthorization(scope, normalizedCaller, capability));
            }
        }

        return Task.FromResult<ImportAuthorization?>(null);
    }

    private sealed record GrantEntry(string CallerId, ImportCapability Capability, ImportScope Scope);
}
