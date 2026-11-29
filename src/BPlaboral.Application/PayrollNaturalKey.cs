namespace BPlaboral.Application;

/// <summary>
/// Clave natural de un registro de nómina, usada para la idempotencia de la importación.
/// </summary>
/// <remarks>
/// <b>DECISIÓN DE DISEÑO:</b> el original no define una clave natural explícita en
/// <c>matriz_nomina</c>; esta reimplementación usa empresa + documento del trabajador + periodo,
/// que son las columnas que identifican de forma estable un registro en la tabla descrita en
/// <c>app/BPlaboral_Analisis_Valoracion_y_Matrices.md</c> (§4.1). Debe validarse con el dueño del producto.
/// </remarks>
public sealed record PayrollNaturalKey
{
    public PayrollNaturalKey(string companyId, string employeeDocument, string period)
    {
        CompanyId = RequireValue(companyId, nameof(companyId));
        EmployeeDocument = RequireValue(employeeDocument, nameof(employeeDocument));
        Period = RequireValue(period, nameof(period));
    }

    public string CompanyId { get; }

    public string EmployeeDocument { get; }

    public string Period { get; }

    public override string ToString() => $"{CompanyId}/{EmployeeDocument}/{Period}";

    private static string RequireValue(string value, string parameterName)
    {
        ArgumentNullException.ThrowIfNull(value, parameterName);

        var trimmed = value.Trim();
        if (trimmed.Length == 0)
        {
            throw new ArgumentException("La clave natural no admite valores vacíos.", parameterName);
        }

        return trimmed;
    }
}
