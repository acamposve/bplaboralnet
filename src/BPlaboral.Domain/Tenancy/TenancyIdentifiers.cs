namespace BPlaboral.Domain.Tenancy;

/// <summary>
/// Reglas comunes de validación de los identificadores de tenencia (inquilino y organización).
/// </summary>
/// <remarks>
/// Se centralizan aquí para que <see cref="TenantId"/> y <see cref="OrganizationId"/> no puedan
/// divergir: un identificador con espacios (de borde o interiores) no es comparable de forma fiable
/// y permitiría construir dos inquilinos distintos que parecen el mismo.
/// </remarks>
internal static class TenancyIdentifiers
{
    /// <summary>Exige un identificador no vacío y sin espacios en blanco.</summary>
    public static string RequireValue(string value, string parameterName)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(value, parameterName);

        foreach (var character in value)
        {
            if (char.IsWhiteSpace(character))
            {
                throw new ArgumentException(
                    $"El identificador '{value}' no admite espacios en blanco.",
                    parameterName);
            }
        }

        return value;
    }
}
