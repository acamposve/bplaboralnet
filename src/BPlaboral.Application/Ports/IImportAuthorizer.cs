using BPlaboral.Application.Authorization;
using BPlaboral.Application.Tenancy;

namespace BPlaboral.Application.Ports;

/// <summary>
/// Decide si un llamador puede ejercer una capacidad de importación en un ámbito.
/// </summary>
/// <remarks>
/// El contrato es deliberadamente estrecho: o se emite una <see cref="ImportAuthorization"/> o se
/// devuelve <c>null</c>. Un <c>null</c> se interpreta como denegación y no incluye motivo detallado,
/// para no filtrar información sobre llamadores, ámbitos ni permisos existentes.
/// </remarks>
public interface IImportAuthorizer
{
    /// <summary>
    /// Resuelve la autorización. Devuelve <c>null</c> si el llamador no es conocido o no tiene la
    /// capacidad en ese ámbito.
    /// </summary>
    Task<ImportAuthorization?> AuthorizeAsync(
        string? callerId,
        ImportCapability capability,
        ImportScope scope,
        CancellationToken cancellationToken = default);
}
