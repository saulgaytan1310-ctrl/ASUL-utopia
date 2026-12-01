using ASUL.Core.Economy;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class PublicServiceTests
{
    [Fact]
    public void Delivery_ShouldRespectConfiguredCapacityAndAvailableBudget()
    {
        var population = CreatePopulation(3);
        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(150m);
        Assert.True(economy.TransferToPublicBudget(budget, 150m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Water, 3, 100m);

        MonthlyPublicServiceReport report = services.DeliverMonthlyServices(population, budget, 1);
        PublicServiceDeliveryLine water = Assert.Single(
            report.Deliveries, item => item.Service == PublicServiceType.Water);

        Assert.Equal(3, water.ResidentsDemanding);
        Assert.Equal(1, water.ResidentsServed);
        Assert.Equal(100m, water.TotalCost);
        Assert.Equal(50m, budget.AvailableBalance);
        Assert.Equal(100m, budget.TotalSpent);
    }

    [Fact]
    public void Delivery_ShouldNotChargeBudgetTwiceForSamePeriod()
    {
        var population = CreatePopulation(2);
        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(500m);
        Assert.True(economy.TransferToPublicBudget(budget, 500m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Water, 2, 100m);

        MonthlyPublicServiceReport first = services.DeliverMonthlyServices(population, budget, 1);
        MonthlyPublicServiceReport repeated = services.DeliverMonthlyServices(population, budget, 1);

        Assert.Same(first, repeated);
        Assert.Equal(200m, budget.TotalSpent);
        Assert.Equal(300m, budget.AvailableBalance);
    }

    [Fact]
    public void Delivery_ShouldRotateResidentPriorityBetweenPeriods()
    {
        var population = new PopulationManager();
        var ids = new[] { Guid.Parse("00000000-0000-0000-0000-000000000001"),
            Guid.Parse("00000000-0000-0000-0000-000000000002"),
            Guid.Parse("00000000-0000-0000-0000-000000000003") };
        for (int i = 0; i < ids.Length; i++)
            population.AddCitizen(new Citizen($"C{i}", 30, "Trabajo", 0m, id: ids[i]));

        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(1000m);
        Assert.True(economy.TransferToPublicBudget(budget, 1000m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Water, 1, 100m);

        MonthlyPublicServiceReport month1 = services.DeliverMonthlyServices(population, budget, 1);
        MonthlyPublicServiceReport month2 = services.DeliverMonthlyServices(population, budget, 2);

        Assert.Equal(ids[0], Assert.Single(month1.Deliveries.Single(x => x.Service == PublicServiceType.Water).ServedCitizenIds));
        Assert.Equal(ids[1], Assert.Single(month2.Deliveries.Single(x => x.Service == PublicServiceType.Water).ServedCitizenIds));
    }

    [Fact]
    public void Education_ShouldOnlyServeResidentsBetweenFiveAndTwentyTwo()
    {
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("Baby", 2, "Cuidados", 0m));
        population.AddCitizen(new Citizen("Child", 8, "Estudiante", 0m));
        population.AddCitizen(new Citizen("Adult", 30, "Trabajo", 0m));
        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(200m);
        Assert.True(economy.TransferToPublicBudget(budget, 200m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Education, 10, 100m);

        MonthlyPublicServiceReport report = services.DeliverMonthlyServices(population, budget, 1);
        PublicServiceDeliveryLine education = report.Deliveries.Single(x => x.Service == PublicServiceType.Education);

        Assert.Equal(1, education.ResidentsDemanding);
        Assert.Equal(1, education.ResidentsServed);
    }

    [Fact]
    public void Environment_ShouldNotBeConfiguredAsAnIndividualResidentService()
    {
        var services = new PublicServiceManager();

        Assert.Throws<NotSupportedException>(() => services.ConfigureCapacity(
            PublicServiceType.Environment, 10, 100m));
        Assert.Equal(0, Assert.Single(
            services.Capacities, item => item.Service == PublicServiceType.Environment).MonthlyCapacity);
    }

    [Fact]
    public void RestoreState_ShouldRejectEnvironmentCapacityAsAnIndividualService()
    {
        var services = new PublicServiceManager();
        PublicServiceCapacity[] invalid = services.Capacities
            .Select(item => item.Service == PublicServiceType.Environment
                ? item with { MonthlyCapacity = 5 }
                : item)
            .ToArray();

        Assert.Throws<InvalidOperationException>(() => services.RestoreState(0, null, invalid));
    }

    [Fact]
    public void RestoreState_ShouldRejectDuplicateServiceDefinitions()
    {
        var services = new PublicServiceManager();
        var duplicate = services.Capacities.ToArray();
        duplicate[1] = duplicate[0];

        Assert.Throws<InvalidOperationException>(() =>
            services.RestoreState(0, null, duplicate));
    }

    [Fact]
    public void HigherPriorityService_ShouldBlockLowerPriorityWhenBudgetCannotFundIt()
    {
        var population = CreatePopulation(1);
        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(100m);
        Assert.True(economy.TransferToPublicBudget(budget, 100m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Water, 1, 200m);
        services.ConfigureCapacity(PublicServiceType.Energy, 1, 50m);

        MonthlyPublicServiceReport report = services.DeliverMonthlyServices(population, budget, 1);

        Assert.Equal(0, report.ServedCount(PublicServiceType.Water));
        Assert.Equal(0, report.ServedCount(PublicServiceType.Energy));
        Assert.Equal(100m, budget.AvailableBalance);
    }

    private static PopulationManager CreatePopulation(int count)
    {
        var population = new PopulationManager();
        for (int i = 0; i < count; i++)
            population.AddCitizen(new Citizen($"Citizen {i}", 30, "Trabajo", 0m));
        return population;
    }
}
