using BPlaboral.Domain.Money;
using Money = BPlaboral.Domain.Money.Money;

namespace BPlaboral.Domain.Tests;

/// <summary>Precisión monetaria: moneda validada y como máximo dos decimales, sin redondeo silencioso.</summary>
public sealed class MoneyTests
{
    [Theory]
    [InlineData("usd")]
    [InlineData("US")]
    [InlineData("USDD")]
    [InlineData("")]
    [InlineData("XXX")]
    [InlineData("12 ")]
    public void Currency_RechazaCodigosInvalidos(string code)
    {
        Assert.ThrowsAny<ArgumentException>(() => new Currency(code));
        Assert.False(Currency.TryCreate(code, out _));
    }

    [Theory]
    [InlineData("USD")]
    [InlineData("EUR")]
    [InlineData("VES")]
    [InlineData("COP")]
    public void Currency_AceptaCodigosConocidos(string code)
    {
        var currency = new Currency(code);

        Assert.Equal(code, currency.Code);
        Assert.Equal(code, currency.ToString());
        Assert.True(Currency.TryCreate(code, out var fromText));
        Assert.Equal(currency, fromText);
    }

    [Fact]
    public void Currency_ExponeElConjuntoAdmitido()
    {
        Assert.Contains("USD", Currency.KnownCodes);
        Assert.DoesNotContain("XXX", Currency.KnownCodes);
    }

    [Fact]
    public void Money_RechazaImporteNegativo()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new BPlaboral.Domain.Money.Money(-0.01m, new Currency("USD")));
    }

    [Fact]
    public void Money_RechazaMasDeDosDecimalesSinRedondear()
    {
        Assert.Throws<ArgumentException>(() => new BPlaboral.Domain.Money.Money(1.234m, new Currency("USD")));
        Assert.Throws<ArgumentException>(() => new BPlaboral.Domain.Money.Money(0.001m, new Currency("USD")));
    }

    [Fact]
    public void Money_AceptaDosDecimalesYValoresEnteros()
    {
        var currency = new Currency("USD");

        var withDecimals = new BPlaboral.Domain.Money.Money(1234.56m, currency);
        var integer = new BPlaboral.Domain.Money.Money(1234m, currency);

        Assert.Equal(1234.56m, withDecimals.Amount);
        Assert.Equal(currency, withDecimals.Currency);
        Assert.Equal(1234m, integer.Amount);
        Assert.Equal("1234.56 USD", withDecimals.ToString());
        Assert.Equal("1234.00 USD", integer.ToString());
    }

    [Fact]
    public void Money_RechazaMonedaNoInicializada()
    {
        Assert.Throws<InvalidOperationException>(() => new BPlaboral.Domain.Money.Money(1m, default));
    }

    [Fact]
    public void PayrollRecord_RechazaMasDeDosDecimalesSinRedondear()
    {
        var key = new BPlaboral.Application.PayrollNaturalKey("1", "12345678", "2024-04");

        Assert.Throws<ArgumentException>(() => new BPlaboral.Application.PayrollRecord(
            key,
            "Persona",
            "Operaciones",
            "Analista",
            "II",
            1200.001m,
            24000m));

        Assert.Throws<ArgumentException>(() => new BPlaboral.Application.PayrollRecord(
            key,
            "Persona",
            "Operaciones",
            "Analista",
            "II",
            1200m,
            24000.001m));
    }
}
