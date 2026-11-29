using BPlaboral.Domain;

namespace BPlaboral.Domain.Tests;

/// <summary>
/// Conjuntos de factores usados por las pruebas. Los mínimos y máximos son los de
/// <c>checkRangos()</c> del JavaScript original y sirven de control de coherencia del catálogo.
/// </summary>
internal static class ValuationFixtures
{
    public static Dictionary<ValuationFactor, int> AdministrativeMinimum() => new()
    {
        [ValuationFactor.Education] = 17,
        [ValuationFactor.Experience] = 25,
        [ValuationFactor.ProblemSolving] = 37,
        [ValuationFactor.Supervision] = 17,
        [ValuationFactor.FinancialResponsibility] = 15,
        [ValuationFactor.Machinery] = 17,
        [ValuationFactor.Contacts] = 10,
        [ValuationFactor.DecisionMaking] = 20,
        [ValuationFactor.Information] = 17,
        [ValuationFactor.PhysicalEffort] = 10,
        [ValuationFactor.MentalDemand] = 15,
        [ValuationFactor.SensoryDemand] = 7,
        [ValuationFactor.EnvironmentalConditions] = 10,
        [ValuationFactor.Hazard] = 17
    };

    public static Dictionary<ValuationFactor, int> AdministrativeMaximum() => new()
    {
        [ValuationFactor.Education] = 125,
        [ValuationFactor.Experience] = 125,
        [ValuationFactor.ProblemSolving] = 150,
        [ValuationFactor.Supervision] = 100,
        [ValuationFactor.FinancialResponsibility] = 60,
        [ValuationFactor.Machinery] = 50,
        [ValuationFactor.Contacts] = 40,
        [ValuationFactor.DecisionMaking] = 80,
        [ValuationFactor.Information] = 70,
        [ValuationFactor.PhysicalEffort] = 30,
        [ValuationFactor.MentalDemand] = 60,
        [ValuationFactor.SensoryDemand] = 30,
        [ValuationFactor.EnvironmentalConditions] = 30,
        [ValuationFactor.Hazard] = 50
    };

    public static Dictionary<ValuationFactor, int> PlantWorkshopMinimum() => new()
    {
        [ValuationFactor.Education] = 40,
        [ValuationFactor.Experience] = 24,
        [ValuationFactor.ProblemSolving] = 46,
        [ValuationFactor.Machinery] = 66,
        [ValuationFactor.Contacts] = 17,
        [ValuationFactor.DecisionMaking] = 6,
        [ValuationFactor.Information] = 6,
        [ValuationFactor.PhysicalEffort] = 20,
        [ValuationFactor.MentalDemand] = 12,
        [ValuationFactor.SensoryDemand] = 12,
        [ValuationFactor.EnvironmentalConditions] = 20,
        [ValuationFactor.Hazard] = 30
    };

    public static Dictionary<ValuationFactor, int> PlantWorkshopMaximum() => new()
    {
        [ValuationFactor.Education] = 120,
        [ValuationFactor.Experience] = 120,
        [ValuationFactor.ProblemSolving] = 140,
        [ValuationFactor.Machinery] = 200,
        [ValuationFactor.Contacts] = 50,
        [ValuationFactor.DecisionMaking] = 20,
        [ValuationFactor.Information] = 20,
        [ValuationFactor.PhysicalEffort] = 60,
        [ValuationFactor.MentalDemand] = 60,
        [ValuationFactor.SensoryDemand] = 60,
        [ValuationFactor.EnvironmentalConditions] = 60,
        [ValuationFactor.Hazard] = 90
    };
}
