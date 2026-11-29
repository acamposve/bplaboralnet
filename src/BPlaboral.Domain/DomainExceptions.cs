namespace BPlaboral.Domain;

/// <summary>
/// Excepción base de las reglas de negocio de BPlaboral.
/// Se usa para que la capa de entrada (API o consola) distinga violaciones de dominio
/// de errores de infraestructura.
/// </summary>
public abstract class BPlaboralDomainException : Exception
{
    protected BPlaboralDomainException(string message)
        : base(message)
    {
    }

    protected BPlaboralDomainException(string message, Exception innerException)
        : base(message, innerException)
    {
    }
}

/// <summary>
/// Se lanza cuando el número de factores enviados no coincide con el que exige la familia del cargo.
/// </summary>
public sealed class InvalidFactorCountException : BPlaboralDomainException
{
    public InvalidFactorCountException(JobFamily family, int expected, int actual)
        : base($"La familia {family} exige {expected} factores y se recibieron {actual}.")
    {
        Family = family;
        Expected = expected;
        Actual = actual;
    }

    public JobFamily Family { get; }

    public int Expected { get; }

    public int Actual { get; }
}

/// <summary>
/// Se lanza cuando un factor enviado no pertenece a la familia del cargo
/// (por ejemplo <c>supervision</c> en planta/taller).
/// </summary>
public sealed class UnknownFactorForFamilyException : BPlaboralDomainException
{
    public UnknownFactorForFamilyException(JobFamily family, ValuationFactor factor)
        : base($"El factor {factor} no existe en la familia {family}.")
    {
        Family = family;
        Factor = factor;
    }

    public JobFamily Family { get; }

    public ValuationFactor Factor { get; }
}

/// <summary>
/// Se lanza cuando el puntaje de un factor queda fuera del rango que define el esquema.
/// </summary>
public sealed class FactorScoreOutOfRangeException : BPlaboralDomainException
{
    public FactorScoreOutOfRangeException(ValuationFactor factor, int value, int minimum, int maximum)
        : base($"El factor {factor} admite valores entre {minimum} y {maximum}; se recibió {value}.")
    {
        Factor = factor;
        Value = value;
        Minimum = minimum;
        Maximum = maximum;
    }

    public ValuationFactor Factor { get; }

    public int Value { get; }

    public int Minimum { get; }

    public int Maximum { get; }
}

/// <summary>
/// Se lanza cuando se intenta usar el valor centinela 999 como puntaje de un factor.
/// El centinela selecciona el modo "acreditación por experiencia laboral" y nunca suma puntos.
/// </summary>
public sealed class SentinelValueNotAllowedException : BPlaboralDomainException
{
    public SentinelValueNotAllowedException(ValuationFactor factor, int sentinel)
        : base(
            $"El valor {sentinel} es un centinela de interfaz (acreditación por experiencia laboral) " +
            $"y no puede usarse como puntaje del factor {factor}. " +
            "Use JobValuation.Create con creditByLaborExperience: true y un puntaje real del factor.")
    {
        Factor = factor;
        Sentinel = sentinel;
    }

    public ValuationFactor Factor { get; }

    public int Sentinel { get; }
}

/// <summary>
/// Se lanza cuando los límites de una banda salarial son incoherentes.
/// </summary>
public sealed class InvalidSalaryBandException : BPlaboralDomainException
{
    public InvalidSalaryBandException(string message)
        : base(message)
    {
    }
}

/// <summary>
/// Se lanza cuando no se alcanza el puntaje mínimo obligatorio de la familia y por tanto no se
/// puede guardar el cargo.
/// </summary>
/// <remarks>
/// Regla de negocio confirmada: 230 es el mínimo administrativo y 290 el de planta/taller.
/// Son umbrales obligatorios y bloquean el guardado; por debajo del mínimo el cargo queda sin grado.
/// </remarks>
public sealed class MinimumScoreNotMetException : BPlaboralDomainException
{
    public MinimumScoreNotMetException(JobFamily family, int minimum, int actual)
        : base(
            $"El puntaje {actual} no alcanza el mínimo obligatorio de {minimum} para la familia {family}. " +
            "El cargo no puede guardarse y queda sin grado asignado.")
    {
        Family = family;
        Minimum = minimum;
        Actual = actual;
    }

    public JobFamily Family { get; }

    public int Minimum { get; }

    public int Actual { get; }
}

/// <summary>
/// Se lanza cuando se pide una distribución de paquetes anuales con datos inutilizables.
/// </summary>
/// <remarks>
/// El nombre evita deliberadamente la palabra "percentil": la clasificación del original es una
/// segmentación relativa al máximo observado, no un cálculo de cuantiles estadísticos.
/// </remarks>
public sealed class InvalidAnnualPackageDistributionException : BPlaboralDomainException
{
    public InvalidAnnualPackageDistributionException(string message)
        : base(message)
    {
    }
}
