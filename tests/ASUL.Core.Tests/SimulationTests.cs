using ASUL.Core.Simulation;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class SimulationTests
{
    [Fact]
    public void NewSimulation_ShouldHave100Citizens() =>
        Assert.Equal(100, new SimulationEngine().Population.TotalPopulation);

    [Fact]
    public void NewSimulation_ShouldHave3Neighborhoods() =>
        Assert.Equal(3, new SimulationEngine().Neighborhoods.TotalNeighborhoods);

    [Fact]
    public void Neighborhoods_ShouldContainAllCitizens()
    {
        var simulation = new SimulationEngine();
        Assert.Equal(simulation.Population.TotalPopulation, simulation.Neighborhoods.TotalPopulation);
    }

    [Fact]
    public void Simulation_ShouldStartAtDayZero() =>
        Assert.Equal(0, new SimulationEngine().CurrentDay);

    [Fact]
    public void SameSeed_ShouldCreateSameInitialPopulation()
    {
        var first = new SimulationEngine(seed: 777);
        var second = new SimulationEngine(seed: 777);
        Assert.Equal(first.Population.Citizens.Select(c => c.Id), second.Population.Citizens.Select(c => c.Id));
        Assert.Equal(first.Population.Citizens.Select(c => c.MonthlyIncome), second.Population.Citizens.Select(c => c.MonthlyIncome));
    }

    [Fact]
    public void AdvanceDay_ShouldDoNothingWhenPaused()
    {
        var simulation = new SimulationEngine();
        simulation.AdvanceDay();
        Assert.Equal(0, simulation.CurrentDay);
    }

    [Fact]
    public void AdvanceDay_ShouldAdvanceWhenRunning()
    {
        var simulation = new SimulationEngine();
        simulation.Start();
        simulation.AdvanceDay();
        Assert.Equal(1, simulation.CurrentDay);
    }

    [Fact]
    public void RemoveCitizen_ShouldKeepPopulationAndNeighborhoodsSynchronized()
    {
        var simulation = new SimulationEngine(seed: 12, initialPopulation: 3);
        Guid citizenId = simulation.Population.Citizens[0].Id;
        Assert.True(simulation.RemoveCitizen(citizenId));
        Assert.Equal(2, simulation.Population.TotalPopulation);
        Assert.Equal(2, simulation.Neighborhoods.TotalPopulation);
        Assert.False(simulation.RemoveCitizen(citizenId));
    }

    [Fact]
    public void MonthlyEconomy_ShouldNotRunBeforeDay30()
    {
        var simulation = new SimulationEngine(seed: 42, initialPopulation: 2);
        simulation.Start();
        for (int day = 0; day < 29; day++)
            simulation.AdvanceDay();
        Assert.Equal(29, simulation.CurrentDay);
        Assert.Null(simulation.LastMonthlyReport);
    }

    [Fact]
    public void SixtiethDay_ShouldRunSecondMonthlyEconomyCycle()
    {
        var simulation = new SimulationEngine(seed: 42, initialPopulation: 2);
        decimal expectedMonthlyIncome = simulation.Population.Citizens.Sum(c => c.MonthlyIncome);
        simulation.Start();
        for (int day = 0; day < 60; day++)
            simulation.AdvanceDay();
        Assert.Equal(60, simulation.CurrentDay);
        Assert.NotNull(simulation.LastMonthlyReport);
        Assert.Equal(2, simulation.LastMonthlyReport!.Period);
        Assert.Equal(expectedMonthlyIncome, simulation.LastMonthlyReport.GrossIncomePaid);
    }

    [Fact]
    public void ThirtiethDay_ShouldRunMonthlyEconomyCycle()
    {
        var simulation = new SimulationEngine(seed: 42, initialPopulation: 2);
        simulation.Start();
        for (int day = 0; day < 30; day++) simulation.AdvanceDay();
        Assert.Equal(30, simulation.CurrentDay);
        Assert.NotNull(simulation.LastMonthlyReport);
        Assert.Equal(1, simulation.LastMonthlyReport!.Period);
    }
    [Fact]
    public void RemoveCitizen_ShouldRejectAnActiveEmploymentContract()
    {
        var simulation = new SimulationEngine(seed: 19, initialPopulation: 0);
        var citizen = new ASUL.Core.Population.Citizen("Alex", 27, "Agricultura", 100m);
        simulation.Population.AddCitizen(citizen);
        simulation.Neighborhoods.AssignCitizen(simulation.Neighborhoods.Neighborhoods[0].Id, citizen);

        var organization = new ASUL.Core.Economy.EconomicOrganization(
            "Cooperativa", ASUL.Core.Economy.OrganizationType.WorkerCooperative, 5000m);
        simulation.Organizations.AddOrganization(organization);
        simulation.LaborMarket.Hire(citizen, organization, 1000m);

        Assert.Throws<InvalidOperationException>(() => simulation.RemoveCitizen(citizen.Id));
        Assert.Equal(1, simulation.Population.TotalPopulation);
        Assert.Equal(1, simulation.Neighborhoods.TotalPopulation);
    }

    [Fact]
    public void RemoveCitizen_ShouldPreserveOutstandingWageDebt()
    {
        var simulation = new SimulationEngine(seed: 20, initialPopulation: 0);
        var citizen = new ASUL.Core.Population.Citizen("María", 31, "Educación", 0m);
        simulation.Population.AddCitizen(citizen);
        simulation.Neighborhoods.AssignCitizen(simulation.Neighborhoods.Neighborhoods[0].Id, citizen);

        var organization = new ASUL.Core.Economy.EconomicOrganization(
            "Cooperativa", ASUL.Core.Economy.OrganizationType.WorkerCooperative, 100m);
        simulation.Organizations.AddOrganization(organization);
        var contract = simulation.LaborMarket.Hire(citizen, organization, 500m);
        simulation.LaborMarket.PayMonthlyPayroll(
            simulation.Population, simulation.Organizations, 1);
        Assert.True(simulation.LaborMarket.Dismiss(citizen, 1));

        Assert.Equal(400m, contract.SalaryArrears);
        Assert.Throws<InvalidOperationException>(() => simulation.RemoveCitizen(citizen.Id));
        Assert.Equal(1, simulation.Population.TotalPopulation);
    }

}
