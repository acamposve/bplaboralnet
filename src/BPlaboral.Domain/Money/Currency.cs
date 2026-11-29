using System.Collections.Frozen;

namespace BPlaboral.Domain.Money;

/// <summary>
/// Código de moneda ISO 4217 restringido al conjunto de monedas que el producto acepta hoy.
/// </summary>
/// <remarks>
/// <b>DECISIÓN DE DISEÑO:</b> se valida contra una lista explícita y no solo contra la forma
/// (tres letras mayúsculas). Un importe con una moneda que el producto no sabe interpretar no debe
/// entrar en el histórico: sumar importes de monedas distintas sin tipo es el error clásico que
/// produce totales sin sentido. Ampliar la lista es un cambio deliberado en un solo sitio.
/// </remarks>
public readonly record struct Currency
{
    private static readonly FrozenSet<string> KnownSet = new[]
    {
        "ARS", "BOB", "BRL", "CAD", "CHF", "CLP", "COP", "DOP",
        "EUR", "GBP", "MXN", "PAB", "PEN", "UYU", "USD", "VES"
    }.ToFrozenSet(StringComparer.Ordinal);

    private readonly string? _code;

    public Currency(string code)
    {
        _code = RequireKnownCode(code);
    }

    /// <summary>Código ISO 4217 de tres letras mayúsculas.</summary>
    /// <exception cref="InvalidOperationException">Si el valor es <c>default(Currency)</c>.</exception>
    public string Code => _code ?? throw new InvalidOperationException(
        "Currency no inicializada. Use new Currency(\"<código ISO 4217>\").");

    /// <summary>Monedas admitidas por el producto.</summary>
    public static IReadOnlyCollection<string> KnownCodes => KnownSet;

    public static bool IsKnown(string? code) => code is not null && KnownSet.Contains(code);

    /// <summary>Construye una moneda a partir de un texto; <c>false</c> si el código no es válido.</summary>
    public static bool TryCreate(string? code, out Currency currency)
    {
        if (!IsKnown(code))
        {
            currency = default;
            return false;
        }

        currency = new Currency(code!);
        return true;
    }

    public override string ToString() => _code ?? string.Empty;

    private static string RequireKnownCode(string code)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        if (code.Length != 3)
        {
            throw new ArgumentException(
                $"El código de moneda '{code}' debe tener exactamente 3 letras (ISO 4217).",
                nameof(code));
        }

        if (!char.IsAsciiLetterUpper(code[0]) || !char.IsAsciiLetterUpper(code[1]) || !char.IsAsciiLetterUpper(code[2]))
        {
            throw new ArgumentException(
                $"El código de moneda '{code}' debe estar en mayúsculas (ISO 4217).",
                nameof(code));
        }

        if (!KnownSet.Contains(code))
        {
            throw new ArgumentException(
                $"La moneda '{code}' no está en el conjunto admitido: {string.Join(", ", KnownSet.Order(StringComparer.Ordinal))}.",
                nameof(code));
        }

        return code;
    }
}
