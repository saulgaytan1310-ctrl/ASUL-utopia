using ASUL.Core.Simulation;
using ASUL.Infrastructure.Persistence;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class PersistenceTests
{
    [Fact]
    public void SimulationSnapshot_ShouldLoadLegacyVersion1()
    {
        var original = new SimulationEngine(seed: 51, initialPopulation: 4);
        SimulationSnapshot current = original.CreateSnapshot();
        var legacy = new SimulationSnapshot(
            1, current.Seed, current.CurrentDay, current.BasicIncomeAmount,
            current.TreasuryBalance, current.Citizens, current.Neighborhoods);

        SimulationEngine loaded = SimulationEngine.FromSnapshot(legacy);

        Assert.Equal(4, loaded.Population.TotalPopulation);
        Assert.Equal(3, loaded.Neighborhoods.TotalNeighborhoods);
        Assert.Equal(0, loaded.Economy.LastProcessedPeriod);
        Assert.Equal(0, loaded.Organizations.TotalOrganizations);
    }

    [Fact]
    public async Task JsonRepository_ShouldPersistOrganizationsPayrollMarketAndPublicBudget()
    {
        string path = Path.Combine(Path.GetTempPath(), $"asul-full-{Guid.NewGuid():N}", "save.json");
        try
        {
            var original = new SimulationEngine(seed: 17, initialPopulation: 0);
            var citizen = new ASUL.Core.Population.Citizen("Alex", 30, "Agricultura", 1000m, 500m);
            original.Population.AddCitizen(citizen);
            Guid neighborhoodId = original.Neighborhoods.Neighborhoods[0].Id;
            original.Neighborhoods.AssignCitizen(neighborhoodId, citizen);

            var organization = new ASUL.Core.Economy.EconomicOrganization(
                "Cooperativa Alimentaria",
                ASUL.Core.Economy.OrganizationType.WorkerCooperative,
                10000m);
            original.Organizations.AddOrganization(organization);
            Assert.True(organization.TryProduce(ASUL.Core.Economy.GoodType.Food, 10m, 10m));
            Assert.NotNull(original.Marketplace.Buy(
                citizen, organization, ASUL.Core.Economy.GoodType.Food, 2m, 20m, 1));
            original.LaborMarket.Hire(citizen, organization, 1000m, 40, 1);

            original.Economy.AddFunds(2000m);
            Assert.True(original.Economy.TransferToPublicBudget(original.PublicBudget, 500m));
            Assert.True(original.PublicBudget.Spend(ASUL.Core.Economy.PublicServiceType.Water, 150m));

            original.Start();
            for (int day = 0; day < 30; day++)
                original.AdvanceDay();
            original.Pause();

            var repository = new JsonSimulationRepository();
            await repository.SaveAsync(original, path);
            SimulationEngine loaded = await repository.LoadAsync(path);

            Assert.Equal(30, loaded.CurrentDay);
            Assert.Equal(1, loaded.Economy.LastProcessedPeriod);
            Assert.Equal(1, loaded.Organizations.TotalOrganizations);
            Assert.Equal(8940m, loaded.Organizations.Organizations[0].CashBalance);
            Assert.Equal(8m, loaded.Organizations.Organizations[0].GetStock(ASUL.Core.Economy.GoodType.Food));
            Assert.Equal(1, loaded.LaborMarket.ActiveEmploymentCount);
            Assert.Equal(1000m, loaded.LaborMarket.Contracts[0].MonthlySalary);
            Assert.Single(loaded.Marketplace.Transactions);
            Assert.Equal(350m, loaded.PublicBudget.AvailableBalance);
            Assert.Equal(2960m, loaded.Population.Citizens[0].Money);
            Assert.Equal(1000m, loaded.LastMonthlyReport!.PayrollPaid);
            Assert.False(loaded.IsRunning);
        }
        finally
        {
            string? directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task JsonRepository_ShouldSaveAndLoadSimulation()
    {
        string path = Path.Combine(Path.GetTempPath(), $"asul-{Guid.NewGuid():N}", "save.json");
        try
        {
            var original = new SimulationEngine(seed: 81, initialPopulation: 12);
            original.Economy.AddFunds(2500m);
            original.Start();
            original.AdvanceDay();
            original.Pause();

            var repository = new JsonSimulationRepository();
            await repository.SaveAsync(original, path);
            SimulationEngine loaded = await repository.LoadAsync(path);

            Assert.Equal(original.CurrentDay, loaded.CurrentDay);
            Assert.Equal(original.Population.TotalPopulation, loaded.Population.TotalPopulation);
            Assert.Equal(original.Neighborhoods.TotalPopulation, loaded.Neighborhoods.TotalPopulation);
            Assert.Equal(2500m, loaded.Economy.TreasuryBalance);
            Assert.False(loaded.IsRunning);
        }
        finally
        {
            string? directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }
    [Fact]
    public async Task JsonRepository_ShouldPreserveMarketHistoryWhenBuyerLeavesPopulation()
    {
        string path = Path.Combine(Path.GetTempPath(), $"asul-history-{Guid.NewGuid():N}", "save.json");
        try
        {
            var original = new SimulationEngine(seed: 29, initialPopulation: 0);
            var citizen = new ASUL.Core.Population.Citizen("Alex", 28, "Comercio", 500m);
            original.Population.AddCitizen(citizen);
            original.Neighborhoods.AssignCitizen(original.Neighborhoods.Neighborhoods[0].Id, citizen);

            var organization = new ASUL.Core.Economy.EconomicOrganization(
                "Cooperativa de Alimentos",
                ASUL.Core.Economy.OrganizationType.WorkerCooperative,
                1000m);
            original.Organizations.AddOrganization(organization);
            Assert.True(organization.TryProduce(ASUL.Core.Economy.GoodType.Food, 5m, 10m));
            Assert.NotNull(original.Marketplace.Buy(
                citizen, organization, ASUL.Core.Economy.GoodType.Food, 1m, 20m, 1));
            original.LaborMarket.Hire(citizen, organization, 250m, 40, 1);

            Assert.True(original.LaborMarket.Dismiss(citizen, 1));

            // Procesar el salario correspondiente al último periodo contratado.
            ASUL.Core.Economy.PayrollReport payroll = original.LaborMarket.PayMonthlyPayroll(
                original.Population,
                original.Organizations,
                1);

            Assert.Equal(250m, payroll.TotalPaid);
            Assert.Equal(0m, payroll.OutstandingWageArrears);

            // Ahora el ciudadano puede retirarse de la población.
            Assert.True(original.RemoveCitizen(citizen.Id));

            var repository = new JsonSimulationRepository();
            await repository.SaveAsync(original, path);
            SimulationEngine loaded = await repository.LoadAsync(path);

            Assert.Empty(loaded.Population.Citizens);
            Assert.Single(loaded.Marketplace.Transactions);
            Assert.Equal(citizen.Id, loaded.Marketplace.Transactions[0].BuyerId);
            Assert.Equal(20m, loaded.Marketplace.TotalSales);
            Assert.Single(loaded.LaborMarket.Contracts);
            Assert.False(loaded.LaborMarket.Contracts[0].IsActive);
        }
        finally
        {
            string? directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task JsonRepository_ShouldPersistBasicNeedsCatalogAndMonthlyAssessment()
    {
        string path = Path.Combine(Path.GetTempPath(), $"asul-needs-{Guid.NewGuid():N}", "save.json");
        try
        {
            var original = new SimulationEngine(seed: 63, initialPopulation: 3);
            var customDefinitions = original.BasicNeeds.Catalog.Definitions
                .Select(item => item with
                {
                    AdultMonthlyCost = item.AdultMonthlyCost + 10m,
                    MinorMonthlyCost = item.MinorMonthlyCost + 5m
                })
                .ToArray();
            original.BasicNeeds.ConfigureCatalog(
                new ASUL.Core.Needs.BasicBasketCatalog(customDefinitions));

            original.Start();
            for (int day = 0; day < 30; day++)
                original.AdvanceDay();
            original.Pause();

            var repository = new JsonSimulationRepository();
            await repository.SaveAsync(original, path);
            SimulationEngine loaded = await repository.LoadAsync(path);

            Assert.Equal(1, loaded.BasicNeeds.LastProcessedPeriod);
            Assert.NotNull(loaded.BasicNeeds.LastReport);
            Assert.Equal(3, loaded.BasicNeeds.LastReport!.AssessedCitizens);
            Assert.Equal(
                original.BasicNeeds.Catalog.GetMonthlyCost(40),
                loaded.BasicNeeds.Catalog.GetMonthlyCost(40));
            Assert.Equal(
                original.BasicNeeds.LastReport!.AverageAffordabilityRatio,
                loaded.BasicNeeds.LastReport!.AverageAffordabilityRatio);
        }
        finally
        {
            string? directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public void SimulationSnapshot_ShouldLoadLegacyVersion2WithoutNeedsAssessment()
    {
        var original = new SimulationEngine(seed: 71, initialPopulation: 2);
        original.Start();
        for (int day = 0; day < 30; day++)
            original.AdvanceDay();
        original.Pause();

        SimulationSnapshot version2 = original.CreateSnapshot() with
        {
            SchemaVersion = 2,
            LastNeedsAssessmentPeriod = 0,
            LastNeedsReport = null,
            BasicNeedsDefinitions = []
        };

        SimulationEngine loaded = SimulationEngine.FromSnapshot(version2);

        Assert.Equal(2, loaded.Population.TotalPopulation);
        Assert.Equal(1, loaded.Economy.LastProcessedPeriod);
        Assert.Equal(0, loaded.BasicNeeds.LastProcessedPeriod);
        Assert.Null(loaded.BasicNeeds.LastReport);
        Assert.Equal(5480m, loaded.BasicNeeds.Catalog.GetMonthlyCost(30));
    }

    [Fact]
    public void SimulationSnapshot_ShouldRejectDuplicateOfferForSameSellerGoodAndPeriod()
    {
        var simulation = new SimulationEngine(seed: 115, initialPopulation: 0);
        var seller = new ASUL.Core.Economy.EconomicOrganization(
            "Cooperativa", ASUL.Core.Economy.OrganizationType.WorkerCooperative, 100m);
        simulation.Organizations.AddOrganization(seller);
        simulation.Marketplace.PublishOffer(
            simulation.Organizations, seller, ASUL.Core.Economy.GoodType.Food, 10m, 1);
        SimulationSnapshot valid = simulation.CreateSnapshot();
        var duplicated = valid with
        {
            MarketOffers = [valid.MarketOffers[0], valid.MarketOffers[0]]
        };

        Assert.Throws<InvalidOperationException>(() =>
            SimulationEngine.FromSnapshot(duplicated));
    }

    [Fact]
    public async Task JsonRepository_ShouldPersistVersion5OffersServicesHouseholdsAndInstitutions()
    {
        string path = Path.Combine(Path.GetTempPath(), $"asul-v4-{Guid.NewGuid():N}", "save.json");
        try
        {
            var original = new SimulationEngine(seed: 104, initialPopulation: 0);
            var citizen = new ASUL.Core.Population.Citizen("Alex", 30, "Agricultura", 3000m);
            original.Population.AddCitizen(citizen);
            original.Neighborhoods.AssignCitizen(original.Neighborhoods.Neighborhoods[0].Id, citizen);

            var seller = new ASUL.Core.Economy.EconomicOrganization(
                "Cooperativa de alimentos",
                ASUL.Core.Economy.OrganizationType.WorkerCooperative,
                1000m);
            original.Organizations.AddOrganization(seller);
            Assert.True(seller.TryProduce(ASUL.Core.Economy.GoodType.Food, 2m, 10m));
            original.Marketplace.PublishOffer(
                original.Organizations, seller, ASUL.Core.Economy.GoodType.Food, 2100m, 1);
            original.Marketplace.PublishOffer(
                original.Organizations, seller, ASUL.Core.Economy.GoodType.Food, 2300m, 2);

            original.Economy.AddFunds(100m);
            Assert.True(original.Economy.TransferToPublicBudget(original.PublicBudget, 100m));
            original.PublicServices.ConfigureCapacity(
                ASUL.Core.Economy.PublicServiceType.Water, 1, 100m);

            original.Start();
            for (int day = 0; day < 30; day++)
                original.AdvanceDay();
            original.Pause();

            var repository = new JsonSimulationRepository();
            await repository.SaveAsync(original, path);
            SimulationEngine loaded = await repository.LoadAsync(path);

            Assert.Equal(5, loaded.CreateSnapshot().SchemaVersion);
            Assert.Equal(2, loaded.Marketplace.Offers.Count);
            Assert.Equal(2100m, Assert.Single(loaded.Marketplace.GetAvailableOffers(
                loaded.Organizations, ASUL.Core.Economy.GoodType.Food, 1)).UnitPrice);
            Assert.Equal(2300m, Assert.Single(loaded.Marketplace.GetAvailableOffers(
                loaded.Organizations, ASUL.Core.Economy.GoodType.Food, 2)).UnitPrice);
            Assert.Equal(1, loaded.PublicServices.LastProcessedPeriod);
            Assert.Equal(1, loaded.Consumption.LastProcessedPeriod);
            Assert.Single(loaded.History.Records);
            Assert.Equal(1, loaded.History.Records[0].Period);
            Assert.NotNull(loaded.LastPublicServiceReport);
            Assert.NotNull(loaded.LastConsumptionReport);
            Assert.True(loaded.LastPublicServiceReport!.HasAccess(citizen.Id, ASUL.Core.Economy.PublicServiceType.Water));
            Assert.Equal(2100m, loaded.LastConsumptionReport!.TotalMarketSpending);
            Assert.Single(loaded.Marketplace.Transactions);
        }
        finally
        {
            string? directory = Path.GetDirectoryName(path);
            if (directory is not null && Directory.Exists(directory))
                Directory.Delete(directory, recursive: true);
        }
    }

    [Fact]
    public async Task JsonRepository_ShouldRoundTripSimulationThroughMemoryStreams()
    {
        var original = new SimulationEngine(seed: 120, initialPopulation: 5);
        var repository = new JsonSimulationRepository();
        await using var stream = new MemoryStream();

        await repository.SaveAsync(original, stream);
        stream.Position = 0;
        SimulationEngine loaded = await repository.LoadAsync(stream);

        Assert.Equal(5, loaded.Population.TotalPopulation);
        Assert.Equal(5, loaded.CreateSnapshot().SchemaVersion);
        Assert.Equal(original.CreateSnapshot().Seed, loaded.CreateSnapshot().Seed);
    }

    [Fact]
    public void Snapshot_ShouldRejectConsumptionCoverageThatContradictsPublicServiceDelivery()
    {
        var original = new SimulationEngine(seed: 122, initialPopulation: 0);
        var citizen = new ASUL.Core.Population.Citizen("Alex", 30, "Trabajo", 0m);
        original.Population.AddCitizen(citizen);
        original.Neighborhoods.AssignCitizen(original.Neighborhoods.Neighborhoods[0].Id, citizen);
        original.Economy.AddFunds(100m);
        Assert.True(original.Economy.TransferToPublicBudget(original.PublicBudget, 100m));
        original.PublicServices.ConfigureCapacity(
            ASUL.Core.Economy.PublicServiceType.Water, 1, 100m);
        original.Start();
        for (int day = 0; day < 30; day++)
            original.AdvanceDay();
        original.Pause();

        SimulationSnapshot snapshot = original.CreateSnapshot();
        var report = snapshot.LastConsumptionReport!;
        var resident = report.Citizens.Single();
        var water = resident.Needs.Single(item => item.Type == ASUL.Core.Needs.BasicNeedType.Water);
        var changedWater = water with
        {
            PubliclyProvidedQuantity = 0m,
            UnmetQuantity = 1m,
            FulfillmentRatio = 0m
        };
        var changedNeeds = resident.Needs
            .Select(item => item.Type == ASUL.Core.Needs.BasicNeedType.Water ? changedWater : item)
            .ToArray();
        decimal basketCost = snapshot.BasicNeedsDefinitions.Sum(item => item.AdultMonthlyCost);
        decimal removedCoverageWeight = water.AdultReferenceCost * water.FulfillmentRatio;
        decimal changedFulfillment = resident.OverallFulfillmentRatio - removedCoverageWeight / basketCost;
        var changedResident = resident with
        {
            Needs = changedNeeds,
            OverallFulfillmentRatio = changedFulfillment
        };
        var changedReport = report with
        {
            Citizens = [changedResident],
            AverageFulfillmentRatio = changedFulfillment,
            FullySatisfiedCitizens = 0,
            CitizensWithUnmetNeeds = 1,
            TotalUnmetNeedUnits = report.TotalUnmetNeedUnits + 1m
        };
        SimulationSnapshot tampered = snapshot with { LastConsumptionReport = changedReport };

        Assert.Throws<InvalidOperationException>(() => SimulationEngine.FromSnapshot(tampered));
    }

    [Fact]
    public void Snapshot_ShouldMigrateVersion3ToVersion5WithoutInventingPastServiceDelivery()
    {
        var source = new SimulationEngine(seed: 121, initialPopulation: 2);
        source.Start();
        for (int day = 0; day < 30; day++)
            source.AdvanceDay();
        source.Pause();

        SimulationSnapshot version3 = source.CreateSnapshot() with
        {
            SchemaVersion = 3,
            MarketOffers = [],
            PublicServiceCapacities = [],
            PublicServicesLastProcessedPeriod = 0,
            LastPublicServiceReport = null,
            ConsumptionLastProcessedPeriod = 0,
            LastConsumptionReport = null
        };

        SimulationEngine migrated = SimulationEngine.FromSnapshot(version3);
        SimulationSnapshot migratedSnapshot = migrated.CreateSnapshot();

        Assert.Equal(5, migratedSnapshot.SchemaVersion);
        Assert.Equal(1, migrated.Economy.LastProcessedPeriod);
        Assert.Equal(0, migrated.PublicServices.LastProcessedPeriod);
        Assert.Null(migrated.LastPublicServiceReport);
        Assert.Equal(0, migrated.Consumption.LastProcessedPeriod);
        Assert.Null(migrated.LastConsumptionReport);
        Assert.Empty(migrated.History.Records);

        migrated.Start();
        for (int day = 0; day < 30; day++)
            migrated.AdvanceDay();
        migrated.Pause();

        Assert.Single(migrated.History.Records);
        Assert.Equal(2, migrated.History.Records[0].Period);
    }

}
