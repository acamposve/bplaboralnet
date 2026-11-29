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
public sealed record ValuationResponse(
    string Family,
    int FactorCount,
    int TotalScore,
    int DetailedMinimumScore,
    bool MeetsDetailedMinimumScore,
    bool CreditByLaborExperience,
    string? Grade);

/// <summary>Segmento de paquete anual con su conteo.</summary>
public sealed record PercentileSegmentResponse(int Option, string Label, int Count);

/// <summary>Solicitud de segmentación de paquetes anuales.</summary>
public sealed record PercentileRequest(List<decimal>? AnnualPackages);

/// <summary>Distribución resultante: máximo, umbrales relativos y conteo por segmento.</summary>
public sealed record PercentileResponse(
    decimal Maximum,
    decimal Threshold25,
    decimal Threshold50,
    decimal Threshold75,
    IReadOnlyList<PercentileSegmentResponse> Segments);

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
