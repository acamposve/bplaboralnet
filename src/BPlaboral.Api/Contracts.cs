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

/// <summary>Fila de nómina enviada a la importación.</summary>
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

/// <summary>
/// Solicitud de importación (previsualización o aplicación).
/// </summary>
/// <remarks>
/// El cliente <b>nombra</b> el inquilino y la organización, pero no define el ámbito: el servidor
/// resuelve el ámbito en su propio registro, con su propia lista de empresas permitidas, y comprueba
/// la autorización del llamador. Un identificador desconocido se trata como denegado.
/// </remarks>
/// <param name="TenantId">Inquilino solicitado. El servidor decide si existe y si el llamador puede usarlo.</param>
/// <param name="OrganizationId">Organización solicitada dentro del inquilino.</param>
/// <param name="Currency">Moneda del lote, código ISO 4217 en mayúsculas (obligatoria).</param>
/// <param name="Rows">Filas del lote.</param>
/// <param name="ConfirmOverwrite">Solo para aplicar: autoriza sobrescribir registros con datos distintos.</param>
public sealed record ImportRequest(
    string? TenantId,
    string? OrganizationId,
    string? Currency,
    List<ImportRowRequest>? Rows,
    bool? ConfirmOverwrite);

/// <summary>Frecuencia de un código de error del lote.</summary>
public sealed record ImportErrorCountResponse(string Code, int Count);

/// <summary>Reconciliación del lote: conteos, sumas y checksum determinista.</summary>
public sealed record ImportReconciliationResponse(
    string Currency,
    int Accepted,
    int Blocked,
    int Rejected,
    decimal TotalMonthlyIncome,
    decimal TotalAnnualPackage,
    string Checksum);

/// <summary>Resultado de la importación, listo para comparar dos ejecuciones por su checksum.</summary>
public sealed record ImportResponse(
    string CallerId,
    string TenantId,
    string OrganizationId,
    string Stage,
    bool DryRun,
    bool Applied,
    int TotalRows,
    int Created,
    int Updated,
    int Unchanged,
    int Blocked,
    int Rejected,
    ImportReconciliationResponse? Reconciliation,
    IReadOnlyList<ImportErrorCountResponse> Errors,
    IReadOnlyList<string> Issues);
