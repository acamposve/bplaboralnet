using System.Globalization;
using BPlaboral.Application.Parsing;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Formato monetario canónico. Cada caso de rechazo corresponde a una forma que el parser anterior
/// aceptaba o interpretaba mal: <c>"1.234"</c> se leía como 1,234 y <c>"1.234,56"</c> como 1234,56.
/// </summary>
public sealed class StrictAmountParserTests
{
    [Theory]
    [InlineData("0", "0")]
    [InlineData("1", "1")]
    [InlineData("1234.5", "1234.5")]
    [InlineData("1234.56", "1234.56")]
    [InlineData("24000", "24000")]
    [InlineData("999999999.99", "999999999.99")]
    public void AceptaFormatoCanonico(string raw, string expected)
    {
        var parsed = StrictAmountParser.TryParse(raw, out var amount, out var error);

        Assert.True(parsed);
        Assert.Null(error);
        Assert.Equal(decimal.Parse(expected, CultureInfo.InvariantCulture), amount);
    }

    [Theory]
    [InlineData("1.234")]
    [InlineData("1,234")]
    [InlineData("1.234,56")]
    [InlineData("1 234")]
    [InlineData("12.345")]
    [InlineData("-1")]
    [InlineData("+1")]
    [InlineData("-1200")]
    [InlineData("1e3")]
    [InlineData("1E3")]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("1.")]
    [InlineData(".5")]
    [InlineData("1.2.3")]
    [InlineData("mil")]
    public void RechazaFormatoNoCanonico(string raw)
    {
        var parsed = StrictAmountParser.TryParse(raw, out _, out var error);

        Assert.False(parsed);
        Assert.NotNull(error);

        // Trazabilidad: el valor crudo viaja en el mensaje para poder localizar la fila de origen.
        Assert.Contains($"'{raw}'", error, StringComparison.Ordinal);
    }

    [Fact]
    public void CodigoDeError_EsElDocumentado()
    {
        Assert.Equal("AMOUNT_FORMAT_INVALID", StrictAmountParser.InvalidFormatCode);
        Assert.Equal(@"^\d+([.]\d{1,2})?$", StrictAmountParser.CanonicalPattern);
    }

    [Theory]
    [InlineData("1.234", "3 decimales")]
    [InlineData("1,234", "coma")]
    [InlineData("1.234,56", "coma")]
    [InlineData("1 234", "espacios")]
    [InlineData("-1", "signos")]
    [InlineData("1e3", "notación científica")]
    [InlineData("12.345", "3 decimales")]
    public void MotivoDelRechazo_ExplicaElProblema(string raw, string expectedFragment)
    {
        Assert.False(StrictAmountParser.TryParse(raw, out _, out var error));
        Assert.NotNull(error);
        Assert.Contains(expectedFragment, error, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void NoInterpretaSeparadorDeMilesComoDecimal()
    {
        // El riesgo documentado: "1.234" no puede entrar como 1,234.
        Assert.False(StrictAmountParser.TryParse("1.234", out var amount, out _));
        Assert.Equal(0m, amount);
    }
}
