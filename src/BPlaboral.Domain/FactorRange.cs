namespace BPlaboral.Domain;

/// <summary>
/// Rango admitido para un factor dentro de una familia de cargo.
/// </summary>
public readonly record struct FactorRange
{
    public FactorRange(ValuationFactor factor, int minimum, int maximum)
    {
        if (minimum > maximum)
        {
            throw new ArgumentOutOfRangeException(
                nameof(minimum),
                minimum,
                $"El mínimo del factor {factor} no puede superar al máximo ({maximum}).");
        }

        Factor = factor;
        Minimum = minimum;
        Maximum = maximum;
    }

    public ValuationFactor Factor { get; }

    public int Minimum { get; }

    public int Maximum { get; }

    public bool Contains(int value) => value >= Minimum && value <= Maximum;
}
