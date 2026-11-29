namespace BPlaboral.Application;

/// <summary>
/// Fila cruda leída del origen de datos históricos, tal como llega del archivo o del sistema anterior.
/// Los valores son texto: el mapeo y la conversión ocurren en la etapa "mapear".
/// </summary>
/// <param name="LineNumber">Número de línea del origen, para trazar errores por fila.</param>
/// <param name="CompanyId">Identificador de empresa.</param>
/// <param name="EmployeeDocument">Documento del trabajador (clave natural).</param>
/// <param name="EmployeeName">Nombre del trabajador.</param>
/// <param name="DepartmentName">Nombre del departamento.</param>
/// <param name="JobName">Nombre del cargo.</param>
/// <param name="Grade">Grado registrado para el cargo.</param>
/// <param name="MonthlyIncome">Ingreso mensual declarado.</param>
/// <param name="AnnualPackage">Paquete anual declarado. Es un dato de entrada: nunca se recalcula.</param>
/// <param name="Period">Periodo al que corresponde el registro (clave natural).</param>
public sealed record PayrollImportRow(
    int LineNumber,
    string CompanyId,
    string EmployeeDocument,
    string EmployeeName,
    string DepartmentName,
    string JobName,
    string Grade,
    string MonthlyIncome,
    string AnnualPackage,
    string Period);
