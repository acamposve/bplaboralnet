namespace BPlaboral.Application.Authorization;

/// <summary>
/// Capacidad de importación que un llamador puede o no tener en un ámbito concreto.
/// </summary>
/// <remarks>
/// <para><b>DECISIÓN DE DISEÑO (por qué no un <c>enum</c>):</b> el valor viaja en mensajes, cabeceras y
/// registros de auditoría, así que necesita un nombre estable (<c>payroll.import.preview</c>) que no
/// dependa del nombre del miembro del enumerador. Además, un <c>enum</c> admite <c>(ImportCapability)42</c>
/// y cualquier código podría inventarse una capacidad que el autorizador no conoce. Con un tipo de
/// valor de constructor privado, el conjunto es cerrado: solo estas dos instancias existen.</para>
/// </remarks>
public readonly record struct ImportCapability
{
    private readonly string? _value;

    private ImportCapability(string value) => _value = value;

    /// <summary>Leer y previsualizar un lote sin escribir nada.</summary>
    public static ImportCapability Preview { get; } = new("payroll.import.preview");

    /// <summary>Aplicar (persistir) un lote.</summary>
    public static ImportCapability Apply { get; } = new("payroll.import.apply");

    /// <summary>Nombre canónico de la capacidad.</summary>
    /// <exception cref="InvalidOperationException">Si el valor es <c>default(ImportCapability)</c>.</exception>
    public string Value => _value ?? throw new InvalidOperationException(
        "ImportCapability no inicializada. Use ImportCapability.Preview o ImportCapability.Apply.");

    public override string ToString() => _value ?? string.Empty;
}
