namespace BPlaboral.Domain.Tenancy;

/// <summary>
/// Identificador del inquilino (tenant) propietario de los datos de nómina.
/// </summary>
/// <remarks>
/// <b>DECISIÓN DE DISEÑO:</b> es un tipo propio y no un <c>string</c> suelto para que el ámbito de
/// aislamiento no pueda perderse por omisión: quien necesite un inquilino tendrá que construirlo y,
/// si el valor es inválido, el error aparece en la frontera y no al persistir datos de otro cliente.
/// No depende del Enterprise Core: aquí solo se modela el identificador, no la identidad.
/// </remarks>
public readonly record struct TenantId
{
    private readonly string? _value;

    public TenantId(string value)
    {
        _value = TenancyIdentifiers.RequireValue(value, nameof(value));
    }

    /// <summary>Identificador validado, sin espacios.</summary>
    /// <exception cref="InvalidOperationException">Si el valor es <c>default(TenantId)</c>.</exception>
    public string Value => _value ?? throw new InvalidOperationException(
        "TenantId no inicializado. Use new TenantId(\"<identificador>\").");

    public override string ToString() => _value ?? string.Empty;
}
