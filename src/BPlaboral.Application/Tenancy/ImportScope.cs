using System.Collections.Frozen;
using BPlaboral.Domain.Tenancy;

namespace BPlaboral.Application.Tenancy;

/// <summary>
/// Ámbito de una importación: inquilino, organización y conjunto explícito de empresas permitidas.
/// </summary>
/// <remarks>
/// <para>El ámbito es la frontera de aislamiento. Se usa en dos sitios y en ambos como obligación, no
/// como sugerencia: el caso de uso rechaza toda fila cuya empresa no esté declarada aquí, y el puerto
/// del repositorio exige el ámbito en cada lectura y escritura.</para>
/// <para>La comparación de empresas es ordinal e insensible a mayúsculas: cambiar el caso de un
/// identificador no puede servir para entrar en un ámbito ajeno.</para>
/// <para>La igualdad es de valor (inquilino, organización y contenido del conjunto) porque el
/// autorizador compara el ámbito solicitado con el concedido y porque el repositorio en memoria
/// agrupa por ámbito.</para>
/// </remarks>
public sealed class ImportScope : IEquatable<ImportScope>
{
    private readonly FrozenSet<string> _companyIds;

    public ImportScope(TenantId tenantId, OrganizationId organizationId, IEnumerable<string> companyIds)
    {
        ArgumentNullException.ThrowIfNull(companyIds);

        var normalized = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var companyId in companyIds)
        {
            if (string.IsNullOrWhiteSpace(companyId))
            {
                throw new ArgumentException(
                    "El ámbito no admite identificadores de empresa vacíos.",
                    nameof(companyIds));
            }

            normalized.Add(companyId.Trim());
        }

        if (normalized.Count == 0)
        {
            throw new ArgumentException(
                "El ámbito debe permitir al menos una empresa.",
                nameof(companyIds));
        }

        TenantId = tenantId;
        OrganizationId = organizationId;
        _companyIds = normalized.ToFrozenSet(StringComparer.OrdinalIgnoreCase);
        CompanyIds = _companyIds;
    }

    public TenantId TenantId { get; }

    public OrganizationId OrganizationId { get; }

    /// <summary>Empresas permitidas dentro de esta organización.</summary>
    public IReadOnlySet<string> CompanyIds { get; }

    /// <summary>Indica si la empresa pertenece al ámbito (comparación ordinal sin distinguir mayúsculas).</summary>
    public bool AllowsCompany(string? companyId) =>
        !string.IsNullOrWhiteSpace(companyId) && _companyIds.Contains(companyId.Trim());

    public bool Equals(ImportScope? other) =>
        other is not null
        && TenantId.Equals(other.TenantId)
        && OrganizationId.Equals(other.OrganizationId)
        && _companyIds.SetEquals(other.CompanyIds);

    public override bool Equals(object? obj) => Equals(obj as ImportScope);

    public override int GetHashCode()
    {
        var hash = new HashCode();
        hash.Add(TenantId);
        hash.Add(OrganizationId);

        // Se recorre en orden determinista para que dos ámbitos iguales den siempre el mismo hash.
        foreach (var companyId in _companyIds.Order(StringComparer.OrdinalIgnoreCase))
        {
            hash.Add(companyId, StringComparer.OrdinalIgnoreCase);
        }

        return hash.ToHashCode();
    }

    public override string ToString() =>
        $"{TenantId}/{OrganizationId} [{string.Join(", ", _companyIds.Order(StringComparer.OrdinalIgnoreCase))}]";
}
