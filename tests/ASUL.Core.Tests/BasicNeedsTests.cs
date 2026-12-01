using ASUL.Core.Needs;
using ASUL.Core.Population;
using ASUL.Core.Simulation;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class BasicNeedsTests
{
    [Fact]
    public void DefaultCatalog_ShouldContainAllSevenBasicNeeds()
    {
        BasicBasketCatalog catalog = BasicBasketCatalog.CreateDefault();

        Assert.Collection(
            catalog.Definitions,
            item => Assert.Equal(BasicNeedType.Food, item.Type),
            item => Assert.Equal(BasicNeedType.Water, item.Type),
            item => Assert.Equal(BasicNeedType.Housing, item.Type),
            item => Assert.Equal(BasicNeedType.Energy, item.Type),
            item => Assert.Equal(BasicNeedType.Healthcare, item.Type),
            item => Assert.Equal(BasicNeedType.Education, item.Type),
            item => Assert.Equal(BasicNeedType.Transport, item.Type));
    }

    [Fact]
    public void DefaultCatalog_ShouldCalculateDifferentAdultAndMinorBasketCosts()
    {
        BasicBasketCatalog catalog = BasicBasketCatalog.CreateDefault();

        Assert.Equal(5480m, catalog.GetMonthlyCost(18));
        Assert.Equal(3600m, catalog.GetMonthlyCost(17));
    }

    [Fact]
    public void Catalog_ShouldRejectDuplicateNeedCategories()
    {
        var definitions = BasicBasketCatalog.CreateDefault().Definitions.ToList();
        definitions[1] = definitions[0] with { Priority = 2 };

        Assert.Throws<ArgumentException>(() => new BasicBasketCatalog(definitions));
    }

    [Fact]
    public void Catalog_ShouldRejectDuplicatePriorities()
    {
        var definitions = BasicBasketCatalog.CreateDefault().Definitions.ToList();
        definitions[1] = definitions[1] with { Priority = definitions[0].Priority };

        Assert.Throws<ArgumentException>(() => new BasicBasketCatalog(definitions));
    }

    [Fact]
    public void Catalog_ShouldRejectNonPositiveCosts()
    {
        var definitions = BasicBasketCatalog.CreateDefault().Definitions.ToList();
        definitions[0] = definitions[0] with { AdultMonthlyCost = 0m };

        Assert.Throws<ArgumentOutOfRangeException>(() => new BasicBasketCatalog(definitions));
    }

    [Fact]
    public void Assessment_ShouldAllocatePurchasingPowerByPriority()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 28, "Agricultura", 2300m);
        population.AddCitizen(citizen);
        var manager = new BasicNeedsManager();

        MonthlyNeedsReport report = manager.Assess(population, 1);
        CitizenNeedsAssessment assessment = Assert.Single(report.Citizens);

        Assert.Equal(5480m, assessment.TotalBasketCost);
        Assert.Equal(2300m, assessment.AffordableAmount);
        Assert.Equal(2300m / 5480m, assessment.AffordabilityRatio);
        Assert.Equal(2100m, Assert.Single(assessment.Needs.Where(item => item.Type == BasicNeedType.Food)).AffordableAmount);
        Assert.Equal(180m, Assert.Single(assessment.Needs.Where(item => item.Type == BasicNeedType.Water)).AffordableAmount);
        Assert.Equal(20m, Assert.Single(assessment.Needs.Where(item => item.Type == BasicNeedType.Housing)).AffordableAmount);
        Assert.Equal(3, assessment.Needs.Count(item => item.AffordableAmount > 0m));
        Assert.False(assessment.CanAffordCompleteBasket);
    }

    [Fact]
    public void Assessment_ShouldRecognizeCitizenWhoCanAffordCompleteBasket()
    {
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("María", 35, "Educación", 6000m));
        var manager = new BasicNeedsManager();

        MonthlyNeedsReport report = manager.Assess(population, 1);

        Assert.Equal(1, report.CitizensAbleToAffordBasket);
        Assert.Equal(0, report.CitizensBelowBasket);
        Assert.True(Assert.Single(report.Citizens).CanAffordCompleteBasket);
        Assert.Equal(1m, report.AverageAffordabilityRatio);
    }

    [Fact]
    public void Assessment_ShouldUseMinorBasketCostsForResidentsUnder18()
    {
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("Sofía", 12, "Estudiante", 3600m));
        var manager = new BasicNeedsManager();

        MonthlyNeedsReport report = manager.Assess(population, 1);

        Assert.Equal(3600m, Assert.Single(report.Citizens).TotalBasketCost);
        Assert.Equal(1m, report.AverageAffordabilityRatio);
    }

    [Fact]
    public void Assessment_ShouldNotDeductMoneyOrPretendAPurchaseOccurred()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Luis", 29, "Comercio", 7000m);
        population.AddCitizen(citizen);
        var manager = new BasicNeedsManager();

        manager.Assess(population, 1);

        Assert.Equal(7000m, citizen.Money);
    }

    [Fact]
    public void Assessment_ShouldBeIdempotentForSamePeriod()
    {
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("Elena", 31, "Salud", 8000m));
        var manager = new BasicNeedsManager();

        MonthlyNeedsReport first = manager.Assess(population, 1);
        MonthlyNeedsReport repeated = manager.Assess(population, 1);

        Assert.Same(first, repeated);
        Assert.Equal(1, manager.LastProcessedPeriod);
    }

    [Fact]
    public void Assessment_ShouldRejectEarlierPeriod()
    {
        var manager = new BasicNeedsManager();
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("Daniel", 22, "Ciencia", 8000m));
        manager.Assess(population, 2);

        Assert.Throws<InvalidOperationException>(() => manager.Assess(population, 1));
    }

    [Fact]
    public void Assessment_ShouldHandleEmptyPopulationWithoutDivisionByZero()
    {
        var manager = new BasicNeedsManager();
        MonthlyNeedsReport report = manager.Assess(new PopulationManager(), 1);

        Assert.Equal(0, report.AssessedCitizens);
        Assert.Equal(0m, report.AverageBasketCost);
        Assert.Equal(0m, report.AverageAffordabilityRatio);
        Assert.Empty(report.Citizens);
    }

    [Fact]
    public void Catalog_ShouldNotChangeAfterFirstAssessment()
    {
        var manager = new BasicNeedsManager();
        manager.Assess(new PopulationManager(), 1);

        Assert.Throws<InvalidOperationException>(
            () => manager.ConfigureCatalog(BasicBasketCatalog.CreateDefault()));
    }

    [Fact]
    public void Simulation_ShouldAssessBasicNeedsOnDay30()
    {
        var simulation = new SimulationEngine(seed: 42, initialPopulation: 4);
        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();

        Assert.Equal(1, simulation.BasicNeeds.LastProcessedPeriod);
        Assert.NotNull(simulation.BasicNeeds.LastReport);
        Assert.Equal(4, simulation.BasicNeeds.LastReport!.AssessedCitizens);
    }
    [Fact]
    public void Assessment_ShouldRejectTamperedReportDuringRestore()
    {
        var population = new PopulationManager();
        population.AddCitizen(new Citizen("Andrea", 27, "Ciencia", 6000m));
        var original = new BasicNeedsManager();
        MonthlyNeedsReport report = original.Assess(population, 1);
        MonthlyNeedsReport tampered = report with { TotalBasketCost = report.TotalBasketCost + 1m };
        var restored = new BasicNeedsManager();

        Assert.Throws<InvalidOperationException>(() =>
            restored.RestoreState(1, tampered, original.Catalog.Definitions));
    }

    [Fact]
    public void Simulation_ShouldNotAssessNeedsBeforeDay30()
    {
        var simulation = new SimulationEngine(seed: 41, initialPopulation: 3);
        simulation.Start();
        for (int day = 0; day < 29; day++)
            simulation.AdvanceDay();

        Assert.Equal(0, simulation.BasicNeeds.LastProcessedPeriod);
        Assert.Null(simulation.BasicNeeds.LastReport);
    }

}
