namespace BPlaboral.Domain;

/// <summary>
/// Factores de valoración observados en el sistema PHP original.
/// El nombre de cada miembro corresponde al campo del formulario PHP y del JavaScript
/// (app/cargos/assets/js/valoracion-adm.js:406-422 y valoracion-taller.js).
/// </summary>
public enum ValuationFactor
{
    /// <summary>PHP: <c>educacion</c>.</summary>
    Education,

    /// <summary>PHP: <c>experiencia</c>.</summary>
    Experience,

    /// <summary>PHP: <c>problemas</c>.</summary>
    ProblemSolving,

    /// <summary>PHP: <c>supervision</c>. Solo familia administrativa (14 factores).</summary>
    Supervision,

    /// <summary>PHP: <c>financiera</c>. Solo familia administrativa (14 factores).</summary>
    FinancialResponsibility,

    /// <summary>PHP: <c>maquinarias</c>.</summary>
    Machinery,

    /// <summary>PHP: <c>contactos</c>.</summary>
    Contacts,

    /// <summary>PHP: <c>decisiones</c>.</summary>
    DecisionMaking,

    /// <summary>PHP: <c>informacion</c>.</summary>
    Information,

    /// <summary>PHP: <c>esfuerzo</c>.</summary>
    PhysicalEffort,

    /// <summary>PHP: <c>mental</c>.</summary>
    MentalDemand,

    /// <summary>PHP: <c>sensorial</c>.</summary>
    SensoryDemand,

    /// <summary>PHP: <c>ambiental</c> — condiciones ambientales.</summary>
    EnvironmentalConditions,

    /// <summary>PHP: <c>riesgo</c>.</summary>
    Hazard
}
