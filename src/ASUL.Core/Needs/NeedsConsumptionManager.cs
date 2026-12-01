using ASUL.Core.Economy;
using ASUL.Core.Population;

namespace ASUL.Core.Needs;

/// <summary>Executes monthly purchases for reference need packages and records unmet need.</summary>
public sealed class NeedsConsumptionManager
{
    public int LastProcessedPeriod { get; private set; }
    public MonthlyConsumptionReport? LastReport { get; private set; }

    public MonthlyConsumptionReport ProcessMonthlyConsumption(
        PopulationManager population,
        BasicBasketCatalog catalog,
        Marketplace marketplace,
        OrganizationManager organizations,
        MonthlyPublicServiceReport publicServices,
        int period)
    {
        ArgumentNullException.ThrowIfNull(population);
        ArgumentNullException.ThrowIfNull(catalog);
        ArgumentNullException.ThrowIfNull(marketplace);
        ArgumentNullException.ThrowIfNull(organizations);
        ArgumentNullException.ThrowIfNull(publicServices);
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (period < LastProcessedPeriod)
            throw new InvalidOperationException("No se puede procesar el consumo de un periodo anterior.");
        if (period == LastProcessedPeriod && LastReport is not null)
            return LastReport;
        if (publicServices.Period != period)
            throw new InvalidOperationException("El informe de servicios públicos debe corresponder al mismo periodo de consumo.");

        // Population insertion order is preserved by snapshots, making rotation reproducible.
        Citizen[] orderedCitizens = population.Citizens.ToArray();
        if (orderedCitizens.Length > 0)
        {
            int start = (period - 1) % orderedCitizens.Length;
            orderedCitizens = orderedCitizens.Skip(start).Concat(orderedCitizens.Take(start)).ToArray();
        }

        var citizenReports = new List<CitizenConsumptionReport>(orderedCitizens.Length);
        foreach (Citizen citizen in orderedCitizens)
        {
            decimal moneyBefore = citizen.Money;
            var lines = new List<NeedConsumptionLine>(catalog.Definitions.Count);

            foreach (NeedBasketDefinition definition in catalog.Definitions)
            {
                PublicServiceType? publicService = ServiceFor(definition.Type);
                decimal publicQuantity = publicService.HasValue &&
                    publicServices.HasAccess(citizen.Id, publicService.Value) ? 1m : 0m;
                decimal quantityToPurchase = 1m - publicQuantity;

                MarketPurchaseResult purchase = quantityToPurchase > 0m
                    ? marketplace.BuyFromBestOffers(
                        citizen, organizations, GoodFor(definition.Type), quantityToPurchase, period)
                    : new MarketPurchaseResult(0m, 0m, 0m, 0m, []);

                decimal fulfilled = Math.Min(1m, publicQuantity + purchase.PurchasedQuantity);
                decimal unmet = 1m - fulfilled;
                lines.Add(new NeedConsumptionLine(
                    definition.Type,
                    definition.DisplayName,
                    definition.AdultMonthlyCost,
                    definition.MinorMonthlyCost,
                    publicQuantity,
                    purchase.PurchasedQuantity,
                    unmet,
                    purchase.TotalSpent,
                    fulfilled));
            }

            decimal totalReferenceCost = lines.Sum(line => citizen.Age < 18
                ? line.MinorReferenceCost : line.AdultReferenceCost);
            decimal weightedFulfillment = totalReferenceCost == 0m
                ? 1m
                : lines.Sum(line => (citizen.Age < 18 ? line.MinorReferenceCost : line.AdultReferenceCost) * line.FulfillmentRatio) / totalReferenceCost;
            decimal totalSpent = moneyBefore - citizen.Money;

            // Explicit experimental heuristic, not a medical or psychological model.
            double healthDelta = (double)((weightedFulfillment - 0.75m) * 1.0m);
            double happinessDelta = (double)((weightedFulfillment - 0.50m) * 2.0m);
            citizen.ChangeCondition(healthDelta, happinessDelta);

            citizenReports.Add(new CitizenConsumptionReport(
                citizen.Id, citizen.Name, moneyBefore, citizen.Money, totalSpent,
                weightedFulfillment, citizen.Health, citizen.Happiness, lines, citizen.Age));
        }

        var report = new MonthlyConsumptionReport(
            period,
            citizenReports.Count,
            citizenReports.Sum(item => item.TotalMarketSpending),
            citizenReports.Count(item => item.OverallFulfillmentRatio >= 1m),
            citizenReports.Count(item => item.OverallFulfillmentRatio < 1m),
            citizenReports.Count == 0 ? 1m : citizenReports.Average(item => item.OverallFulfillmentRatio),
            citizenReports.Sum(item => item.Needs.Sum(need => need.UnmetQuantity)),
            citizenReports);

        LastProcessedPeriod = period;
        LastReport = report;
        return report;
    }

    public void RestoreState(
        int lastProcessedPeriod,
        MonthlyConsumptionReport? lastReport,
        BasicBasketCatalog catalog)
    {
        if (lastProcessedPeriod < 0)
            throw new ArgumentOutOfRangeException(nameof(lastProcessedPeriod));
        ArgumentNullException.ThrowIfNull(catalog);
        if ((lastProcessedPeriod == 0) != (lastReport is null))
            throw new InvalidOperationException("El periodo y el informe de consumo no son coherentes.");
        if (lastReport is not null)
        {
            ValidateReport(lastReport, catalog);
            if (lastReport.Period != lastProcessedPeriod)
                throw new InvalidOperationException("El periodo del informe de consumo no coincide con el periodo procesado.");
        }
        LastProcessedPeriod = lastProcessedPeriod;
        LastReport = lastReport;
    }

    public static GoodType GoodFor(BasicNeedType type) => type switch
    {
        BasicNeedType.Food => GoodType.Food,
        BasicNeedType.Water => GoodType.PotableWaterPackage,
        BasicNeedType.Housing => GoodType.HousingServicePackage,
        BasicNeedType.Energy => GoodType.Energy,
        BasicNeedType.Healthcare => GoodType.HealthcareServicePackage,
        BasicNeedType.Education => GoodType.EducationServicePackage,
        BasicNeedType.Transport => GoodType.PublicTransportServicePackage,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    public static PublicServiceType? ServiceFor(BasicNeedType type) => type switch
    {
        BasicNeedType.Food => null,
        BasicNeedType.Water => PublicServiceType.Water,
        BasicNeedType.Housing => PublicServiceType.SocialHousing,
        BasicNeedType.Energy => PublicServiceType.Energy,
        BasicNeedType.Healthcare => PublicServiceType.BasicHealthcare,
        BasicNeedType.Education => PublicServiceType.Education,
        BasicNeedType.Transport => PublicServiceType.PublicTransport,
        _ => throw new ArgumentOutOfRangeException(nameof(type))
    };

    private static void ValidateReport(MonthlyConsumptionReport report, BasicBasketCatalog catalog)
    {
        if (report.Period < 1 || report.AssessedCitizens < 0 ||
            report.TotalMarketSpending < 0m || report.FullySatisfiedCitizens < 0 ||
            report.CitizensWithUnmetNeeds < 0 ||
            report.FullySatisfiedCitizens + report.CitizensWithUnmetNeeds != report.AssessedCitizens ||
            report.AverageFulfillmentRatio is < 0m or > 1m || report.TotalUnmetNeedUnits < 0m)
            throw new InvalidOperationException("El informe mensual de consumo contiene valores inválidos.");
        ArgumentNullException.ThrowIfNull(report.Citizens);
        if (report.Citizens.Count != report.AssessedCitizens ||
            report.Citizens.Any(item => item is null) ||
            report.Citizens.Select(item => item.CitizenId).Distinct().Count() != report.AssessedCitizens)
            throw new InvalidOperationException("Los residentes del informe de consumo no coinciden con el total declarado.");

        foreach (CitizenConsumptionReport citizen in report.Citizens)
        {
            if (citizen.CitizenId == Guid.Empty || string.IsNullOrWhiteSpace(citizen.CitizenName) ||
                citizen.MoneyBefore < 0m || citizen.MoneyAfter < 0m ||
                citizen.Age is < 0 or > 120 ||
                citizen.TotalMarketSpending < 0m || citizen.MoneyBefore - citizen.TotalMarketSpending != citizen.MoneyAfter ||
                citizen.OverallFulfillmentRatio is < 0m or > 1m ||
                citizen.HealthAfter is < 0d or > 100d || citizen.HappinessAfter is < 0d or > 100d)
                throw new InvalidOperationException("Un estado individual de consumo contiene valores inválidos.");
            ArgumentNullException.ThrowIfNull(citizen.Needs);
            if (citizen.Needs.Count != catalog.Definitions.Count ||
                citizen.Needs.Any(line => line is null) ||
                citizen.Needs.Select(line => line.Type).Distinct().Count() != catalog.Definitions.Count)
                throw new InvalidOperationException("El detalle individual de consumo no coincide con el catálogo.");

            foreach (NeedConsumptionLine line in citizen.Needs)
            {
                NeedBasketDefinition definition = catalog.Definitions.SingleOrDefault(
                    item => item.Type == line.Type)
                    ?? throw new InvalidOperationException("Una categoría del informe no existe en el catálogo.");
                PublicServiceType? publicService = ServiceFor(line.Type);
                if (!Enum.IsDefined(line.Type) || string.IsNullOrWhiteSpace(line.DisplayName) ||
                    line.DisplayName != definition.DisplayName ||
                    line.AdultReferenceCost != definition.AdultMonthlyCost ||
                    line.MinorReferenceCost != definition.MinorMonthlyCost ||
                    line.PubliclyProvidedQuantity is < 0m or > 1m ||
                    line.PurchasedQuantity is < 0m or > 1m ||
                    line.PubliclyProvidedQuantity + line.PurchasedQuantity > 1m ||
                    (publicService is null && line.PubliclyProvidedQuantity != 0m) ||
                    line.UnmetQuantity is < 0m or > 1m || line.AmountSpent < 0m ||
                    line.FulfillmentRatio is < 0m or > 1m ||
                    line.UnmetQuantity != 1m - line.FulfillmentRatio ||
                    line.FulfillmentRatio != line.PubliclyProvidedQuantity + line.PurchasedQuantity)
                    throw new InvalidOperationException("Una línea de consumo contiene cantidades inconsistentes.");
            }

            decimal expectedSpent = citizen.Needs.Sum(line => line.AmountSpent);
            decimal adultCost = citizen.Needs.Sum(line => line.AdultReferenceCost);
            decimal minorCost = citizen.Needs.Sum(line => line.MinorReferenceCost);
            decimal adultFulfillment = adultCost == 0m ? 1m :
                citizen.Needs.Sum(line => line.AdultReferenceCost * line.FulfillmentRatio) / adultCost;
            decimal minorFulfillment = minorCost == 0m ? 1m :
                citizen.Needs.Sum(line => line.MinorReferenceCost * line.FulfillmentRatio) / minorCost;
            bool fulfillmentMatches = citizen.Age is null
                // Reports written before v5 did not persist age. Accept either historical
                // weighting so existing v4 snapshots remain loadable.
                ? citizen.OverallFulfillmentRatio == adultFulfillment ||
                  citizen.OverallFulfillmentRatio == minorFulfillment
                : citizen.OverallFulfillmentRatio == (citizen.Age.Value < 18
                    ? minorFulfillment : adultFulfillment);
            if (expectedSpent != citizen.TotalMarketSpending || !fulfillmentMatches)
                throw new InvalidOperationException("Los gastos o el cumplimiento individual no coinciden con el detalle de necesidades.");
        }

        decimal expectedSpending = report.Citizens.Sum(item => item.TotalMarketSpending);
        decimal expectedUnmet = report.Citizens.Sum(item => item.Needs.Sum(need => need.UnmetQuantity));
        decimal expectedAverage = report.AssessedCitizens == 0 ? 1m : report.Citizens.Average(item => item.OverallFulfillmentRatio);
        if (report.TotalMarketSpending != expectedSpending ||
            report.TotalUnmetNeedUnits != expectedUnmet ||
            report.AverageFulfillmentRatio != expectedAverage ||
            report.FullySatisfiedCitizens != report.Citizens.Count(item => item.OverallFulfillmentRatio >= 1m) ||
            report.CitizensWithUnmetNeeds != report.Citizens.Count(item => item.OverallFulfillmentRatio < 1m))
            throw new InvalidOperationException("Los agregados del informe de consumo no coinciden con los registros individuales.");
    }
}

public sealed record NeedConsumptionLine(
    BasicNeedType Type,
    string DisplayName,
    decimal AdultReferenceCost,
    decimal MinorReferenceCost,
    decimal PubliclyProvidedQuantity,
    decimal PurchasedQuantity,
    decimal UnmetQuantity,
    decimal AmountSpent,
    decimal FulfillmentRatio);

public sealed record CitizenConsumptionReport(
    Guid CitizenId,
    string CitizenName,
    decimal MoneyBefore,
    decimal MoneyAfter,
    decimal TotalMarketSpending,
    decimal OverallFulfillmentRatio,
    double HealthAfter,
    double HappinessAfter,
    IReadOnlyList<NeedConsumptionLine> Needs,
    int? Age = null);

public sealed record MonthlyConsumptionReport(
    int Period,
    int AssessedCitizens,
    decimal TotalMarketSpending,
    int FullySatisfiedCitizens,
    int CitizensWithUnmetNeeds,
    decimal AverageFulfillmentRatio,
    decimal TotalUnmetNeedUnits,
    IReadOnlyList<CitizenConsumptionReport> Citizens);
