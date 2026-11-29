using System.Globalization;

namespace BPlaboral.Domain.Money;

/// <summary>
/// Importe monetario con moneda y precisión controlada: no negativo y como máximo dos decimales.
/// </summary>
/// <remarks>
/// <para><b>DECISIÓN DE DISEÑO:</b> más de dos decimales se <b>rechaza</b>, no se redondea. Redondear en
/// silencio oculta un error de origen (un importe con tres decimales suele venir de una división o de
/// una exportación con otra escala) y hace imposible reconstruir qué se importó realmente.</para>
/// <para>Se conserva el <c>decimal</c> de .NET (base 10, sin error binario) porque los importes se
/// persisten y se suman; <c>double</c> no es una opción para dinero.</para>
/// </remarks>
public readonly record struct Money
{
    private const int MaximumScale = 2;

    public Money(decimal amount, Currency currency)
    {
        // Fuerza la validación de la moneda: un default(Currency) no tiene código y no debe poder
        // combinarse con un importe.
        _ = currency.Code;

        if (amount < 0m)
        {
            throw new ArgumentOutOfRangeException(
                nameof(amount),
                amount,
                "El importe monetario no puede ser negativo.");
        }

        if (decimal.Round(amount, MaximumScale) != amount)
        {
            throw new ArgumentException(
                $"El importe {amount.ToString(CultureInfo.InvariantCulture)} tiene más de {MaximumScale} decimales; " +
                "se rechaza en lugar de redondearlo.",
                nameof(amount));
        }

        Amount = amount;
        Currency = currency;
    }

    public decimal Amount { get; }

    public Currency Currency { get; }

    public override string ToString() => string.Create(
        CultureInfo.InvariantCulture,
        $"{Amount:0.00} {Currency.Code}");
}
