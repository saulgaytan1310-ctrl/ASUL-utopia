using ASUL.Core.Economy;
using ASUL.Core.Simulation;
using ASUL.Core.Statistics;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class StatisticsTests
{
    [Fact]
    public void Capture_ShouldIncludeEconomyAndOrganizationIndicators()
    {
        var simulation = new SimulationEngine(seed: 4, initialPopulation: 0);
        var organization = new EconomicOrganization("Empresa de Energía", OrganizationType.PublicEnterprise, 1000m);
        simulation.Organizations.AddOrganization(organization);
        simulation.Economy.AddFunds(2000m);
        simulation.Economy.TransferToPublicBudget(simulation.PublicBudget, 500m);

        SimulationStatistics statistics = SimulationStatistics.Capture(simulation);

        Assert.Equal(1, statistics.Organizations);
        Assert.Equal(1, statistics.PublicEnterprises);
        Assert.Equal(0, statistics.ActiveEmploymentContracts);
        Assert.Equal(1500m, statistics.TreasuryBalance);
        Assert.Equal(500m, statistics.PublicBudgetBalance);
    }
    [Fact]
    public void Capture_ShouldIncludeBasicNeedsAffordabilityIndicators()
    {
        var simulation = new SimulationEngine(seed: 8, initialPopulation: 2);
        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();

        SimulationStatistics statistics = SimulationStatistics.Capture(simulation);

        Assert.Equal(1, statistics.NeedsAssessmentPeriod);
        Assert.True(statistics.AverageBasketCost > 0m);
        Assert.InRange(statistics.AverageBasketAffordability, 0m, 1m);
        Assert.Equal(2, statistics.CitizensAbleToAffordBasket + statistics.CitizensBelowBasket);
    }

}
