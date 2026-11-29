using BPlaboral.Application.Reconciliation;
using BPlaboral.Application.Tenancy;
using BPlaboral.Domain.Money;

namespace BPlaboral.Application;

/// <summary>
/// Etapas explícitas del proceso de importación: autorizar, leer, mapear, validar, previsualizar y
/// aplicar.
/// </summary>
public enum ImportStage
{
    Read = 1,
    Map = 2,
    Validate = 3,
    Preview = 4,
    Apply = 5,
    Completed = 6,

    /// <summary>
    /// Etapa de autorización. Es la etapa final de un informe denegado: la ejecución se detuvo antes
    /// de leer el origen y de tocar el repositorio.
    /// </summary>
    Authorization = 7
}

/// <summary>
/// Resultado previsto para una fila. En modo simulación (<c>DryRun</c>) describe qué ocurriría al aplicar.
/// </summary>
public enum ImportDecision
{
    /// <summary>La clave natural no existe en el destino.</summary>
    Create = 1,

    /// <summary>La clave natural existe y los datos difieren: se actualizaría.</summary>
    Update = 2,

    /// <summary>La clave natural existe con los mismos datos: no se toca (idempotencia).</summary>
    Unchanged = 3,

    /// <summary>La clave natural existe con datos distintos y no se autorizó sobrescribir.</summary>
    BlockedOverwriteNeedsConfirmation = 4,

    /// <summary>La fila tiene errores y no se importa.</summary>
    Rejected = 5
}

/// <summary>Opciones del proceso de importación.</summary>
public sealed record ImportOptions
{
    /// <summary>Por defecto la importación simula (<c>true</c>). Solo con <c>--apply</c> se escribe.</summary>
    public bool DryRun { get; init; } = true;

    /// <summary>Autorización explícita para sobrescribir registros existentes con datos distintos.</summary>
    public bool ConfirmOverwrite { get; init; }

    /// <summary>
    /// Moneda del lote. Es obligatoria y explícita: no hay moneda por defecto, porque un importe sin
    /// moneda declarada es un importe ambiguo y las sumas de la reconciliación dependen de ella.
    /// </summary>
    public required Currency Currency { get; init; }
}

/// <summary>Error asociado a una fila y a la etapa que lo detectó.</summary>
public sealed record ImportRowIssue(int LineNumber, ImportStage Stage, string Code, string Message);

/// <summary>Decisión por fila con su justificación.</summary>
public sealed record ImportRowOutcome(int LineNumber, ImportDecision Decision, string Detail);

/// <summary>Frecuencia de un código de error dentro del lote, para el informe y el diagnóstico.</summary>
public sealed record ImportIssueSummary(string Code, int Count);

/// <summary>Informe de la importación, apto para consumo humano y para pruebas.</summary>
public sealed record ImportReport(
    string Source,
    ImportStage Stage,
    bool DryRun,
    bool Applied,
    int TotalRows,
    int Created,
    int Updated,
    int Unchanged,
    int Blocked,
    int Rejected,
    IReadOnlyList<ImportRowIssue> Issues,
    IReadOnlyList<ImportRowOutcome> Rows)
{
    public bool HasIssues => Issues.Count > 0;

    /// <summary>
    /// Ámbito sobre el que se ejecutó (el de la autorización, no uno aportado por el llamador).
    /// <c>null</c> solo en un informe denegado sin ámbito resuelto.
    /// </summary>
    public ImportScope? Scope { get; init; }

    /// <summary>
    /// Reconciliación del lote (moneda, conteos, sumas y checksum). <c>null</c> si no se llegó a
    /// procesar el lote (por ejemplo, autorización denegada).
    /// </summary>
    public ImportReconciliation? Reconciliation { get; init; }

    /// <summary>Códigos de error del lote ordenados por frecuencia descendente y luego por código.</summary>
    public IReadOnlyList<ImportIssueSummary> ErrorSummary { get; init; } = [];

    /// <summary><c>false</c> si la ejecución se detuvo por falta de autorización.</summary>
    public bool Authorized { get; init; } = true;

    /// <summary>Llamador al que se atribuye la ejecución (o el que fue denegado).</summary>
    public string? CallerId { get; init; }

    /// <summary>Motivo de la denegación, para el operador. No se expone a clientes externos.</summary>
    public string? DenialReason { get; init; }
}
