using System.Globalization;
using System.Text.RegularExpressions;

namespace BPlaboral.Application.Parsing;

/// <summary>
/// Parser estricto de importes monetarios procedentes de archivos históricos.
/// </summary>
/// <remarks>
/// <para><b>Único formato admitido</b> (invariante canónico): <c>^\d+([.]\d{1,2})?$</c>, es decir,
/// dígitos con punto como separador decimal y como máximo dos decimales. No se admite separador de
/// miles, ni coma decimal, ni signos, ni notación científica, ni espacios.</para>
/// <para><b>Riesgo documentado que resuelve:</b> el parser anterior normalizaba la coma a punto y
/// delegaba en <c>decimal.TryParse</c>, de modo que <c>"1.234"</c> entraba como 1,234 (mil veces menor)
/// y <c>"1.234,56"</c> como 1234,56. Ese fallo silencioso sobre datos económicos es el peor tipo de
/// defecto: el sistema queda con importes equivocados sin ningún error visible. Al exigir el formato
/// canónico, esos textos se rechazan con <see cref="InvalidFormatCode"/> y la fila no se escribe; el
/// valor crudo viaja en el mensaje para poder rastrear el origen.</para>
/// <para><b>Consecuencia operativa:</b> los archivos deben exportarse con punto decimal y sin
/// separador de miles. Es una restricción deliberada: prefiero rechazar y pedir una exportación
/// correcta a adivinar la intención de un formato ambiguo.</para>
/// </remarks>
public static partial class StrictAmountParser
{
    /// <summary>Código de error de todo importe con formato no canónico.</summary>
    public const string InvalidFormatCode = "AMOUNT_FORMAT_INVALID";

    /// <summary>Formato canónico admitido, expuesto para documentación y pruebas.</summary>
    public const string CanonicalPattern = @"^\d+([.]\d{1,2})?$";

    [GeneratedRegex(CanonicalPattern, RegexOptions.CultureInvariant)]
    private static partial Regex CanonicalAmount();

    /// <summary>
    /// Intenta convertir un importe. Devuelve <c>false</c> y un mensaje con el valor crudo si el texto
    /// no está exactamente en el formato canónico.
    /// </summary>
    public static bool TryParse(string? raw, out decimal amount, out string? error)
    {
        amount = 0m;
        error = null;

        if (string.IsNullOrWhiteSpace(raw))
        {
            error = $"Importe vacío: '{raw}'. Se esperaban dígitos con punto decimal y hasta 2 decimales.";
            return false;
        }

        if (!CanonicalAmount().IsMatch(raw))
        {
            error = $"Importe '{raw}' con formato no canónico: {DescribeProblem(raw)}. " +
                "Formato admitido: dígitos con punto decimal y hasta 2 decimales (por ejemplo 1234.56); " +
                "no se admiten separadores de miles, coma decimal, signos, exponentes ni espacios.";
            return false;
        }

        if (!decimal.TryParse(raw, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out amount))
        {
            // El valor cumple el patrón pero excede la capacidad de decimal: se informa como formato
            // inválido para no dejar la fila sin trazabilidad.
            error = $"Importe '{raw}' fuera del rango representable.";
            return false;
        }

        return true;
    }

    private static string DescribeProblem(string raw)
    {
        foreach (var character in raw)
        {
            if (char.IsWhiteSpace(character))
            {
                return "contiene espacios en blanco";
            }
        }

        if (raw.Contains(','))
        {
            return "se detectó una coma (coma decimal o separador de miles)";
        }

        if (raw.Contains('e') || raw.Contains('E'))
        {
            return "se detectó notación científica";
        }

        if (raw[0] == '-' || raw[0] == '+')
        {
            return "no se admiten signos";
        }

        var dot = raw.IndexOf('.', StringComparison.Ordinal);
        if (dot >= 0)
        {
            var decimals = raw.Length - dot - 1;
            if (dot == 0)
            {
                return "falta la parte entera";
            }

            if (decimals > 2)
            {
                return $"tiene {decimals} decimales y solo se admiten 2";
            }
        }

        return "solo se admiten dígitos y un punto decimal";
    }
}
