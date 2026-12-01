using ASUL.Core.Economy;
using ASUL.Core.Needs;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class NeedsConsumptionTests
{
    [Fact]
    public void Consumption_ShouldPurchaseAvailableFoodAndRecordUnmetOtherNeeds()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Agricultura", 5000m);
        population.AddCitizen(citizen);

        var seller = new EconomicOrganization("Cooperativa Alimentaria", OrganizationType.WorkerCooperative, 1000m);
        Assert.True(seller.TryProduce(GoodType.Food, 1m, 10m));
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 2100m);

        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);
        BasicBasketCatalog catalog = BasicBasketCatalog.CreateDefault();
        var consumption = new NeedsConsumptionManager();

        MonthlyConsumptionReport report = consumption.ProcessMonthlyConsumption(
            population, catalog, market, organizations, serviceReport, 1);

        CitizenConsumptionReport resident = Assert.Single(report.Citizens);
        NeedConsumptionLine food = resident.Needs.Single(item => item.Type == BasicNeedType.Food);
        Assert.Equal(1m, food.PurchasedQuantity);
        Assert.Equal(0m, food.UnmetQuantity);
        Assert.Equal(2100m, resident.TotalMarketSpending);
        Assert.Equal(2900m, resident.MoneyAfter);
        Assert.Equal(0m, seller.GetStock(GoodType.Food));
        Assert.Equal(1m, market.Transactions.Single().Quantity);
        Assert.Equal(1, report.CitizensWithUnmetNeeds);
        Assert.Equal(6, resident.Needs.Count(item => item.UnmetQuantity > 0m));
        Assert.Equal(2100m / 5480m, report.AverageFulfillmentRatio);
    }

    [Fact]
    public void PublicServiceAccess_ShouldReplaceMarketPurchaseForThatNeed()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 10000m);
        population.AddCitizen(citizen);

        var seller = new EconomicOrganization("Servicios privados", OrganizationType.PrivateCompany, 1000m);
        Assert.True(seller.TryProduce(GoodType.PotableWaterPackage, 1m, 10m));
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.PotableWaterPackage, 120m);

        var budget = new PublicBudgetManager();
        var economy = new EconomyManager(500m);
        economy.AddFunds(100m);
        Assert.True(economy.TransferToPublicBudget(budget, 100m));
        var services = new PublicServiceManager();
        services.ConfigureCapacity(PublicServiceType.Water, 1, 100m);
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);

        var consumption = new NeedsConsumptionManager();
        MonthlyConsumptionReport report = consumption.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), market, organizations, serviceReport, 1);
        NeedConsumptionLine water = Assert.Single(report.Citizens[0].Needs, item => item.Type == BasicNeedType.Water);

        Assert.Equal(1m, water.PubliclyProvidedQuantity);
        Assert.Equal(0m, water.PurchasedQuantity);
        Assert.Equal(0m, water.AmountSpent);
        Assert.Equal(1m, seller.GetStock(GoodType.PotableWaterPackage));
        Assert.DoesNotContain(market.Transactions, item => item.Good == GoodType.PotableWaterPackage);
    }

    [Fact]
    public void Consumption_ShouldBuyOnlyWhatCashAndInventoryAllow()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 1000m);
        population.AddCitizen(citizen);
        var seller = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 100m);
        Assert.True(seller.TryProduce(GoodType.Food, 0.2m, 10m));
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 2100m);
        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);

        var consumption = new NeedsConsumptionManager();
        MonthlyConsumptionReport report = consumption.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), market, organizations, serviceReport, 1);
        NeedConsumptionLine food = Assert.Single(report.Citizens[0].Needs, item => item.Type == BasicNeedType.Food);

        Assert.Equal(0.2m, food.PurchasedQuantity);
        Assert.Equal(0.8m, food.UnmetQuantity);
        Assert.Equal(420m, food.AmountSpent);
        Assert.Equal(580m, citizen.Money);
        Assert.Equal(0m, seller.GetStock(GoodType.Food));
    }

    [Fact]
    public void Consumption_ShouldBeIdempotentWithinPeriod()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 5000m);
        population.AddCitizen(citizen);
        var seller = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 100m);
        Assert.True(seller.TryProduce(GoodType.Food, 1m, 10m));
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 2100m);
        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);
        var manager = new NeedsConsumptionManager();

        MonthlyConsumptionReport first = manager.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), market, organizations, serviceReport, 1);
        decimal balanceAfterFirst = citizen.Money;
        MonthlyConsumptionReport second = manager.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), market, organizations, serviceReport, 1);

        Assert.Same(first, second);
        Assert.Equal(balanceAfterFirst, citizen.Money);
        Assert.Single(market.Transactions);
    }

    [Fact]
    public void Consumption_ShouldApplyTheDocumentedHeuristicOnlyOncePerPeriod()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 0m);
        citizen.RestoreState(40d, 40d, 0m, null, null);
        population.AddCitizen(citizen);
        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);
        var manager = new NeedsConsumptionManager();
        BasicBasketCatalog catalog = BasicBasketCatalog.CreateDefault();

        MonthlyConsumptionReport first = manager.ProcessMonthlyConsumption(
            population, catalog, new Marketplace(), new OrganizationManager(), serviceReport, 1);
        double healthAfterFirst = citizen.Health;
        double happinessAfterFirst = citizen.Happiness;
        MonthlyConsumptionReport repeated = manager.ProcessMonthlyConsumption(
            population, catalog, new Marketplace(), new OrganizationManager(), serviceReport, 1);

        Assert.Equal(0m, first.AverageFulfillmentRatio);
        Assert.Equal(39.25d, healthAfterFirst);
        Assert.Equal(39d, happinessAfterFirst);
        Assert.Same(first, repeated);
        Assert.Equal(healthAfterFirst, citizen.Health);
        Assert.Equal(happinessAfterFirst, citizen.Happiness);
    }

    [Fact]
    public void Consumption_ShouldRaiseHeuristicIndicatorsWhenEveryNeedIsCovered()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 10m);
        citizen.RestoreState(40d, 40d, 0m, null, null);
        population.AddCitizen(citizen);
        var organizations = new OrganizationManager();
        var market = new Marketplace();
        foreach (NeedBasketDefinition definition in BasicBasketCatalog.CreateDefault().Definitions)
        {
            GoodType good = NeedsConsumptionManager.GoodFor(definition.Type);
            var seller = new EconomicOrganization(
                $"Proveedor {definition.Type}", OrganizationType.PrivateCompany, 10m);
            Assert.True(seller.TryProduce(good, 1m, 0.01m));
            organizations.AddOrganization(seller);
            market.PublishOffer(organizations, seller, good, 0.01m);
        }
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(
            population, new PublicBudgetManager(), 1);

        var manager = new NeedsConsumptionManager();
        MonthlyConsumptionReport report = manager.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), market, organizations, serviceReport, 1);

        Assert.Equal(1m, report.AverageFulfillmentRatio);
        Assert.Equal(0, report.CitizensWithUnmetNeeds);
        Assert.Equal(40.25d, citizen.Health);
        Assert.Equal(41d, citizen.Happiness);
        Assert.Equal(9.93m, citizen.Money);
    }

    [Fact]
    public void Consumption_ShouldRejectAReportFromDifferentPublicServicePeriod()
    {
        var population = new PopulationManager();
        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);
        var manager = new NeedsConsumptionManager();

        Assert.Throws<InvalidOperationException>(() => manager.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), new Marketplace(),
            new OrganizationManager(), serviceReport, 2));
    }
    [Fact]
    public void RestoreState_ShouldRejectConsumptionReportWithTamperedTotals()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 30, "Trabajo", 5000m);
        population.AddCitizen(citizen);
        var budget = new PublicBudgetManager();
        var services = new PublicServiceManager();
        MonthlyPublicServiceReport serviceReport = services.DeliverMonthlyServices(population, budget, 1);
        var manager = new NeedsConsumptionManager();
        MonthlyConsumptionReport report = manager.ProcessMonthlyConsumption(
            population, BasicBasketCatalog.CreateDefault(), new Marketplace(),
            new OrganizationManager(), serviceReport, 1);
        MonthlyConsumptionReport tampered = report with
        {
            TotalMarketSpending = report.TotalMarketSpending + 1m
        };
        var restored = new NeedsConsumptionManager();

        Assert.Throws<InvalidOperationException>(() =>
            restored.RestoreState(1, tampered, BasicBasketCatalog.CreateDefault()));
    }

}
