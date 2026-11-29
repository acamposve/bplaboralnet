using BPlaboral.Api;
using BPlaboral.Application;
using BPlaboral.Domain;

var builder = WebApplication.CreateBuilder(args);

// Sustitutos provisionales hasta que exista el Enterprise Core: almacén en memoria y autorizador local.
builder.Services.AddSingleton<ImportRepositoryHolder>();

var importScopes = ImportHostConfiguration.CreateScopeRegistry();
builder.Services.AddSingleton(importScopes);
builder.Services.AddSingleton(ImportHostConfiguration.CreateAuthorizer(importScopes));

var app = builder.Build();

app.MapGet("/health", () => Results.Ok(new { status = "ok", product = "BPlaboral" }));

app.MapPost("/api/valuations", (ValuationRequest request) =>
{
    try
    {
        var valuation = BuildValuation(request);

        string? grade = null;
        if (request.Scale is { Count: > 0 })
        {
            var scale = new GradeScale(
                valuation.Family,
                request.Scale.Select(range => new GradeRange(range.Grade, range.Minimum, range.Maximum)));

            // Aplica el umbral mínimo obligatorio: por debajo del mínimo no hay grado, aunque la
            // escala cubra el puntaje. La acreditación por experiencia laboral no interviene.
            grade = valuation.AssignGrade(scale);
        }

        return Results.Ok(new ValuationResponse(
            valuation.Family.ToString(),
            valuation.Scheme.FactorCount,
            valuation.TotalScore,
            valuation.DetailedMinimumScore,
            valuation.MeetsDetailedMinimumScore,
            valuation.CreditByLaborExperience,
            valuation.Acreditacion,
            valuation.MeetsDetailedMinimumScore,
            grade));
    }
    catch (BPlaboralDomainException ex)
    {
        return Problem(ex.Message);
    }
    catch (ArgumentException ex)
    {
        return Problem(ex.Message);
    }
});

app.MapGet("/api/salary-bands", (
    decimal? firstGradeMinimum,
    decimal? gradeIncreasePercent,
    decimal? stepIncreasePercent,
    int? gradeCount) =>
{
    if (firstGradeMinimum is null || gradeIncreasePercent is null || stepIncreasePercent is null || gradeCount is null)
    {
        return Problem("Se requieren firstGradeMinimum, gradeIncreasePercent, stepIncreasePercent y gradeCount.");
    }

    try
    {
        var bands = SalaryBandBuilder.BuildMonthly(
            firstGradeMinimum.Value,
            gradeIncreasePercent.Value,
            stepIncreasePercent.Value,
            gradeCount.Value);

        return Results.Ok(bands.Select(band => new
        {
            band.Grade,
            band.Minimum,
            band.Midpoint,
            band.Maximum,
            band.Width
        }));
    }
    catch (BPlaboralDomainException ex)
    {
        return Problem(ex.Message);
    }
    catch (ArgumentException ex)
    {
        return Problem(ex.Message);
    }
});

// Segmentación por porcentaje del MÁXIMO OBSERVADO. No es un cálculo de percentiles estadísticos:
// el nombre del endpoint lo dice de forma explícita para no inducir a error.
app.MapPost("/api/annual-packages/relative-segments", (AnnualPackageSegmentsRequest request) =>
{
    if (request.AnnualPackages is null || request.AnnualPackages.Count == 0)
    {
        return Problem("Se requiere al menos un paquete anual en annualPackages.");
    }

    try
    {
        var distribution = new AnnualPackageDistribution(request.AnnualPackages);

        var segments = new List<AnnualPackageSegmentResponse>
        {
            new(1, "Paquete anual desde el 75 % del máximo observado hasta el máximo (incluye el máximo)", distribution.CountIn(AnnualPackageSegment.From75ToMaximum)),
            new(2, "Paquete anual desde el 50 % y por debajo del 75 % del máximo observado", distribution.CountIn(AnnualPackageSegment.From50To75)),
            new(3, "Paquete anual desde el 25 % y por debajo del 50 % del máximo observado", distribution.CountIn(AnnualPackageSegment.From25To50)),
            new(4, "Paquete anual por debajo del 25 % del máximo observado", distribution.CountIn(AnnualPackageSegment.Below25))
        };

        return Results.Ok(new AnnualPackageSegmentsResponse(
            distribution.Maximum,
            distribution.Threshold25,
            distribution.Threshold50,
            distribution.Threshold75,
            segments));
    }
    catch (BPlaboralDomainException ex)
    {
        return Problem(ex.Message);
    }
    catch (ArgumentException ex)
    {
        return Problem(ex.Message);
    }
});

// Importación de históricos: previsualización y aplicación con ámbito, moneda y autorización resueltos
// en el servidor. Ver ImportEndpoints.cs.
app.MapImportEndpoints();

await app.RunAsync();

static IResult Problem(string message) =>
    Results.Problem(detail: message, statusCode: StatusCodes.Status400BadRequest, title: "Solicitud inválida");

static JobValuation BuildValuation(ValuationRequest request)
{
    if (!Enum.TryParse<JobFamily>(request.Family, ignoreCase: true, out var family))
    {
        throw new ArgumentException(
            $"Familia '{request.Family}' desconocida. Valores admitidos: {nameof(JobFamily.Administrative)}, {nameof(JobFamily.PlantWorkshop)}.");
    }

    if (request.Factors is null || request.Factors.Count == 0)
    {
        throw new ArgumentException("Se requieren los puntajes por factor.");
    }

    var scores = new Dictionary<ValuationFactor, int>(request.Factors.Count);
    foreach (var (name, value) in request.Factors)
    {
        if (!Enum.TryParse<ValuationFactor>(name, ignoreCase: true, out var factor))
        {
            throw new ArgumentException($"Factor '{name}' desconocido.");
        }

        scores[factor] = value;
    }

    return JobValuation.Create(family, scores, request.CreditByLaborExperience);
}

/// <summary>Punto de entrada expuesto para pruebas de integración de la API.</summary>
public partial class Program
{
}
