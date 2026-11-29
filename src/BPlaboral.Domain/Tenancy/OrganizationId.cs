namespace BPlaboral.Domain.Tenancy;

/// <summary>
/// Identificador de la organización (unidad de negocio) dentro de un inquilino.
/// </summary>
/// <remarks>
/// El ámbito de importación se define por inquilino + organización + empresas permitidas. Separar la
/// organización del inquilino permite que dos unidades de la misma empresa compartan despliegue sin
/// compartir datos.
/// </remarks>
public readonly record struct OrganizationId
{
    private readonly string? _value;

    public OrganizationId(string value)
    {
        _value = TenancyIdentifiers.RequireValue(value, nameof(value));
    }

    /// <summary>Identificador validado, sin espacios.</summary>
    /// <exception cref="InvalidOperationException">Si el valor es <c>default(OrganizationId)</c>.</exception>
    public string Value => _value ?? throw new InvalidOperationException(
        "OrganizationId no inicializado. Use new OrganizationId(\"<identificador>\").");

    public override string ToString() => _value ?? string.Empty;
}
