namespace BPlaboral.Application;

/// <summary>
/// Registro de nómina tal como se persiste.
/// </summary>
/// <remarks>
/// <b>REGLA DEL PRODUCTO:</b> el paquete anual se ingresa o importa directamente y nunca se recalcula
/// ni se sobrescribe sin confirmación. Por eso este tipo no expone constructores derivados ni factores:
/// el valor recibido se conserva literalmente.
/// </remarks>
public sealed record PayrollRecord
{
    public PayrollRecord(
        PayrollNaturalKey key,
        string employeeName,
        string departmentName,
        string jobName,
        string grade,
        decimal monthlyIncome,
        decimal annualPackage)
    {
        ArgumentNullException.ThrowIfNull(key);

        if (monthlyIncome < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(monthlyIncome), monthlyIncome, "El ingreso mensual no puede ser negativo.");
        }

        if (annualPackage < 0m)
        {
            throw new ArgumentOutOfRangeException(nameof(annualPackage), annualPackage, "El paquete anual no puede ser negativo.");
        }

        if (decimal.Round(monthlyIncome, 2) != monthlyIncome)
        {
            throw new ArgumentException(
                $"El ingreso mensual {monthlyIncome} tiene más de 2 decimales; se rechaza en lugar de redondearlo.",
                nameof(monthlyIncome));
        }

        if (decimal.Round(annualPackage, 2) != annualPackage)
        {
            throw new ArgumentException(
                $"El paquete anual {annualPackage} tiene más de 2 decimales; se rechaza en lugar de redondearlo.",
                nameof(annualPackage));
        }

        Key = key;
        EmployeeName = employeeName ?? string.Empty;
        DepartmentName = departmentName ?? string.Empty;
        JobName = jobName ?? string.Empty;
        Grade = grade ?? string.Empty;
        MonthlyIncome = monthlyIncome;
        AnnualPackage = annualPackage;
    }

    public PayrollNaturalKey Key { get; }

    public string EmployeeName { get; }

    public string DepartmentName { get; }

    public string JobName { get; }

    public string Grade { get; }

    public decimal MonthlyIncome { get; }

    /// <summary>Paquete anual declarado/importado. No se calcula a partir del ingreso mensual.</summary>
    public decimal AnnualPackage { get; }

    /// <summary>
    /// Indica si el registro existente difiere del entrante en algún dato económico o de clasificación.
    /// </summary>
    public bool HasSameDataAs(PayrollRecord other)
    {
        ArgumentNullException.ThrowIfNull(other);

        return MonthlyIncome == other.MonthlyIncome
            && AnnualPackage == other.AnnualPackage
            && string.Equals(Grade, other.Grade, StringComparison.Ordinal)
            && string.Equals(JobName, other.JobName, StringComparison.Ordinal)
            && string.Equals(DepartmentName, other.DepartmentName, StringComparison.Ordinal)
            && string.Equals(EmployeeName, other.EmployeeName, StringComparison.Ordinal);
    }
}
