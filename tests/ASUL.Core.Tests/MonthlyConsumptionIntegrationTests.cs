using ASUL.Core.Economy;
using ASUL.Core.Needs;
using ASUL.Core.Population;
using ASUL.Core.Simulation;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class MonthlyConsumptionIntegrationTests
{
    [Fact]
    public void SimulationMonth_ShouldDeliverPublicWaterThenPurchaseOtherAvailableNeeds()
    {
        var simulation = new SimulationEngine(seed: 91, initialPopulation: 0);
        var citizen = new Citizen("Alex", 30, "Agricultura", 3000m);
        simulation.Population.AddCitizen(citizen);
        simulation.Neighborhoods.AssignCitizen(simulation.Neighborhoods.Neighborhoods[0].Id, citizen);

        var seller = new EconomicOrganization(
            "Cooperativa alimentaria", OrganizationType.WorkerCooperative, 1000m);
        Assert.True(seller.TryProduce(GoodType.Food, 1m, 10m));
        simulation.Organizations.AddOrganization(seller);
        simulation.Marketplace.PublishOffer(
            simulation.Organizations, seller, GoodType.Food, 2100m);

        simulation.Economy.AddFunds(100m);
        Assert.True(simulation.Economy.TransferToPublicBudget(simulation.PublicBudget, 100m));
        simulation.PublicServices.ConfigureCapacity(PublicServiceType.Water, 1, 100m);

        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        Assert.NotNull(simulation.LastPublicServiceReport);
        Assert.NotNull(simulation.LastConsumptionReport);
        Assert.True(simulation.LastPublicServiceReport!.HasAccess(citizen.Id, PublicServiceType.Water));
        Assert.Equal(2100m, simulation.LastConsumptionReport!.TotalMarketSpending);
        Assert.Equal(900m, citizen.Money);
        Assert.Equal(0m, simulation.PublicBudget.AvailableBalance);
        Assert.Equal(1, simulation.Marketplace.Transactions.Count);
        Assert.Equal(0m, seller.GetStock(GoodType.Food));
    }

    [Fact]
    public void SimulationWithNoMarketSupply_ShouldRecordUnmetNeedsWithoutInventingTransactions()
    {
        var simulation = new SimulationEngine(seed: 92, initialPopulation: 1);
        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        Assert.NotNull(simulation.LastConsumptionReport);
        Assert.Empty(simulation.Marketplace.Transactions);
        Assert.Equal(7m, simulation.LastConsumptionReport!.TotalUnmetNeedUnits);
        Assert.Equal(0m, simulation.LastConsumptionReport.TotalMarketSpending);
    }

    [Fact]
    public void PublicServiceAndConsumptionPeriods_ShouldAdvanceTogether()
    {
        var simulation = new SimulationEngine(seed: 93, initialPopulation: 2);
        simulation.Start();
        for (int day = 0; day < 60; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        Assert.Equal(2, simulation.PublicServices.LastProcessedPeriod);
        Assert.Equal(2, simulation.Consumption.LastProcessedPeriod);
        Assert.Equal(2, simulation.BasicNeeds.LastProcessedPeriod);
        Assert.Equal(2, simulation.Economy.LastProcessedPeriod);
    }
}
