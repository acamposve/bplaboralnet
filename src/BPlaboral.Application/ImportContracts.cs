namespace BPlaboral.Application;

/// <summary>
/// Etapas explícitas del proceso de importación: leer, mapear, validar, previsualizar y aplicar.
/// </summary>
public enum ImportStage
{
    Read = 1,
    Map = 2,
    Validate = 3,
    Preview = 4,
    Apply = 5,
    Completed = 6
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
}

/// <summary>Error asociado a una fila y a la etapa que lo detectó.</summary>
public sealed record ImportRowIssue(int LineNumber, ImportStage Stage, string Code, string Message);

/// <summary>Decisión por fila con su justificación.</summary>
public sealed record ImportRowOutcome(int LineNumber, ImportDecision Decision, string Detail);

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
}
