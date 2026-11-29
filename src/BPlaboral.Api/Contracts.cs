namespace BPlaboral.Api;

/// <summary>Solicitud de cálculo de valoración.</summary>
/// <param name="Family">Familia del cargo: <c>Administrative</c> o <c>PlantWorkshop</c>.</param>
/// <param name="Factors">Puntaje por factor, con el nombre del enumerador como clave (por ejemplo <c>Education</c>).</param>
/// <param name="CreditByLaborExperience">Marca de acreditación por experiencia laboral (centinela 999 del original).</param>
/// <param name="Scale">Escala de grados opcional para resolver el grado del puntaje.</param>
public sealed record ValuationRequest(
    string Family,
    Dictionary<string, int>? Factors,
    bool CreditByLaborExperience,
    List<GradeRangeRequest>? Scale);

/// <summary>Grado con su intervalo de puntaje.</summary>
public sealed record GradeRangeRequest(string Grade, int Minimum, int Maximum);

/// <summary>Resultado de la valoración.</summary>
/// <param name="Acreditacion">Columna <c>acreditacion</c> del original: 1 si hay acreditación por experiencia laboral (999), 0 si no.</param>
/// <param name="CanBeSaved">Indica si el cargo puede guardarse: exige alcanzar el mínimo obligatorio de la familia.</param>
/// <param name="Grade">Grado asignado, o <c>null</c> si el puntaje no alcanza el mínimo obligatorio o ninguna banda lo cubre.</param>
public sealed record ValuationResponse(
    string Family,
    int FactorCount,
    int TotalScore,
    int DetailedMinimumScore,
    bool MeetsDetailedMinimumScore,
    bool CreditByLaborExperience,
    int Acreditacion,
    bool CanBeSaved,
    string? Grade);

/// <summary>Segmento de la distribución de paquetes anuales con su conteo.</summary>
/// <param name="SegmentCode">Código del selector original: 1, 2, 3, 4 o 99.</param>
/// <param name="Label">Descripción en porcentaje del máximo observado (no es un percentil estadístico).</param>
public sealed record AnnualPackageSegmentResponse(int SegmentCode, string Label, int Count);

/// <summary>Solicitud de segmentación de paquetes anuales por porcentaje del máximo observado.</summary>
public sealed record AnnualPackageSegmentsRequest(List<decimal>? AnnualPackages);

/// <summary>Distribución resultante: máximo observado, umbrales relativos y conteo por segmento.</summary>
public sealed record AnnualPackageSegmentsResponse(
    decimal Maximum,
    decimal Threshold25,
    decimal Threshold50,
    decimal Threshold75,
    IReadOnlyList<AnnualPackageSegmentResponse> Segments);

/// <summary>Fila de nómina enviada a la previsualización de importación.</summary>
public sealed record ImportRowRequest(
    string CompanyId,
    string EmployeeDocument,
    string EmployeeName,
    string DepartmentName,
    string JobName,
    string Grade,
    string MonthlyIncome,
    string AnnualPackage,
    string Period);

/// <summary>Solicitud de previsualización de importación (siempre en modo simulación).</summary>
public sealed record ImportPreviewRequest(List<ImportRowRequest>? Rows);

/// <summary>Resumen de la previsualización.</summary>
public sealed record ImportPreviewResponse(
    string Stage,
    bool DryRun,
    int TotalRows,
    int Created,
    int Updated,
    int Unchanged,
    int Blocked,
    int Rejected,
    IReadOnlyList<string> Issues);
