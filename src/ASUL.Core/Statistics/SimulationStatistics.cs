using ASUL.Core.Simulation;

namespace ASUL.Core.Statistics;

public sealed record SimulationStatistics(
    int Day,
    int Population,
    int Neighborhoods,
    double AverageAge,
    double AverageHealth,
    double AverageHappiness,
    decimal TreasuryBalance)
{
    public int Organizations { get; init; }
    public int PrivateCompanies { get; init; }
    public int WorkerCooperatives { get; init; }
    public int PublicEnterprises { get; init; }
    public int ActiveEmploymentContracts { get; init; }
    public decimal MarketSales { get; init; }
    public decimal PublicBudgetBalance { get; init; }
    public int NeedsAssessmentPeriod { get; init; }
    public decimal AverageBasketCost { get; init; }
    public decimal AverageBasketAffordability { get; init; }
    public int CitizensAbleToAffordBasket { get; init; }
    public int CitizensBelowBasket { get; init; }
    public int PublicServicesPeriod { get; init; }
    public int PublicServiceSlotsDelivered { get; init; }
    public decimal PublicServiceCost { get; init; }
    public int ConsumptionPeriod { get; init; }
    public decimal ActualMarketConsumptionSpending { get; init; }
    public decimal AverageNeedFulfillment { get; init; }
    public int CitizensWithAllNeedsCovered { get; init; }
    public int CitizensWithUnmetNeeds { get; init; }
    public decimal TotalUnmetNeedUnits { get; init; }

    public static SimulationStatistics Capture(SimulationEngine engine)
    {
        ArgumentNullException.ThrowIfNull(engine);
        return new SimulationStatistics(
            engine.CurrentDay,
            engine.Population.TotalPopulation,
            engine.Neighborhoods.TotalNeighborhoods,
            engine.Population.AverageAge,
            engine.Population.AverageHealth,
            engine.Population.AverageHappiness,
            engine.Economy.TreasuryBalance)
        {
            Organizations = engine.Organizations.TotalOrganizations,
            PrivateCompanies = engine.Organizations.PrivateCompanyCount,
            WorkerCooperatives = engine.Organizations.WorkerCooperativeCount,
            PublicEnterprises = engine.Organizations.PublicEnterpriseCount,
            ActiveEmploymentContracts = engine.LaborMarket.ActiveEmploymentCount,
            MarketSales = engine.Marketplace.TotalSales,
            PublicBudgetBalance = engine.PublicBudget.AvailableBalance,
            NeedsAssessmentPeriod = engine.BasicNeeds.LastProcessedPeriod,
            AverageBasketCost = engine.BasicNeeds.LastReport?.AverageBasketCost ?? 0m,
            AverageBasketAffordability = engine.BasicNeeds.LastReport?.AverageAffordabilityRatio ?? 0m,
            CitizensAbleToAffordBasket = engine.BasicNeeds.LastReport?.CitizensAbleToAffordBasket ?? 0,
            CitizensBelowBasket = engine.BasicNeeds.LastReport?.CitizensBelowBasket ?? 0,
            PublicServicesPeriod = engine.PublicServices.LastProcessedPeriod,
            PublicServiceSlotsDelivered = engine.LastPublicServiceReport?.TotalServiceSlotsDelivered ?? 0,
            PublicServiceCost = engine.LastPublicServiceReport?.TotalCost ?? 0m,
            ConsumptionPeriod = engine.Consumption.LastProcessedPeriod,
            ActualMarketConsumptionSpending = engine.LastConsumptionReport?.TotalMarketSpending ?? 0m,
            AverageNeedFulfillment = engine.LastConsumptionReport?.AverageFulfillmentRatio ?? 0m,
            CitizensWithAllNeedsCovered = engine.LastConsumptionReport?.FullySatisfiedCitizens ?? 0,
            CitizensWithUnmetNeeds = engine.LastConsumptionReport?.CitizensWithUnmetNeeds ?? 0,
            TotalUnmetNeedUnits = engine.LastConsumptionReport?.TotalUnmetNeedUnits ?? 0m
        };
    }
}
