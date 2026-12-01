using ASUL.Core.Population;

namespace ASUL.Core.Needs;

/// <summary>
/// Estimates whether residents' current cash balances could cover the reference basket.
/// It deliberately does not deduct money or claim that goods/services were purchased or delivered.
/// </summary>
public sealed class BasicNeedsManager
{
    public BasicBasketCatalog Catalog { get; private set; }
    public int LastProcessedPeriod { get; private set; }
    public MonthlyNeedsReport? LastReport { get; private set; }

    public BasicNeedsManager(BasicBasketCatalog? catalog = null)
    {
        Catalog = catalog ?? BasicBasketCatalog.CreateDefault();
    }

    /// <summary>Changes experimental basket parameters before the first monthly assessment.</summary>
    public void ConfigureCatalog(BasicBasketCatalog catalog)
    {
        ArgumentNullException.ThrowIfNull(catalog);
        if (LastProcessedPeriod > 0)
            throw new InvalidOperationException("El catálogo no puede modificarse después de iniciar las evaluaciones mensuales.");
        Catalog = catalog;
    }

    public MonthlyNeedsReport Assess(PopulationManager population, int period)
    {
        ArgumentNullException.ThrowIfNull(population);
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (period < LastProcessedPeriod)
            throw new InvalidOperationException("No se puede evaluar un periodo anterior al último registrado.");
        if (period == LastProcessedPeriod && LastReport is not null)
            return LastReport;

        CitizenNeedsAssessment[] assessments = population.Citizens
            .OrderBy(citizen => citizen.Id)
            .Select(AssessCitizen)
            .ToArray();

        decimal totalBasketCost = assessments.Sum(item => item.TotalBasketCost);
        decimal totalAvailableCash = assessments.Sum(item => item.AvailableCash);
        decimal totalAffordable = assessments.Sum(item => item.AffordableAmount);
        int populationCount = assessments.Length;

        var report = new MonthlyNeedsReport(
            period,
            populationCount,
            totalBasketCost,
            totalAvailableCash,
            totalAffordable,
            populationCount == 0 ? 0m : totalBasketCost / populationCount,
            populationCount == 0 ? 0m : assessments.Average(item => item.AffordabilityRatio),
            assessments.Count(item => item.CanAffordCompleteBasket),
            assessments.Count(item => !item.CanAffordCompleteBasket),
            assessments);

        LastProcessedPeriod = period;
        LastReport = report;
        return report;
    }

    public void RestoreState(
        int lastProcessedPeriod,
        MonthlyNeedsReport? lastReport,
        IEnumerable<NeedBasketDefinition> definitions)
    {
        if (lastProcessedPeriod < 0)
            throw new ArgumentOutOfRangeException(nameof(lastProcessedPeriod));
        ArgumentNullException.ThrowIfNull(definitions);

        BasicBasketCatalog restoredCatalog = new(definitions);
        if ((lastProcessedPeriod == 0) != (lastReport is null))
            throw new InvalidOperationException("El periodo y el informe de necesidades guardados no son coherentes.");
        if (lastReport is not null)
        {
            ValidateReport(lastReport, restoredCatalog);
            if (lastReport.Period != lastProcessedPeriod)
                throw new InvalidOperationException("El periodo del informe no coincide con el último periodo procesado.");
        }

        Catalog = restoredCatalog;
        LastProcessedPeriod = lastProcessedPeriod;
        LastReport = lastReport;
    }

    private CitizenNeedsAssessment AssessCitizen(Citizen citizen)
    {
        decimal remainingCash = citizen.Money;
        decimal totalCost = 0m;
        decimal affordableAmount = 0m;
        var lines = new List<NeedAffordabilityLine>(Catalog.Definitions.Count);

        foreach (NeedBasketDefinition definition in Catalog.Definitions)
        {
            decimal required = citizen.Age < 18
                ? definition.MinorMonthlyCost
                : definition.AdultMonthlyCost;
            decimal affordable = Math.Min(remainingCash, required);
            decimal ratio = required == 0m ? 1m : affordable / required;

            lines.Add(new NeedAffordabilityLine(
                definition.Type,
                definition.DisplayName,
                definition.Priority,
                required,
                affordable,
                ratio));

            remainingCash -= affordable;
            totalCost = checked(totalCost + required);
            affordableAmount = checked(affordableAmount + affordable);
        }

        decimal totalRatio = totalCost == 0m ? 1m : affordableAmount / totalCost;
        return new CitizenNeedsAssessment(
            citizen.Id,
            citizen.Name,
            citizen.Age,
            citizen.Money,
            totalCost,
            affordableAmount,
            totalRatio,
            lines);
    }

    private static void ValidateReport(MonthlyNeedsReport report, BasicBasketCatalog catalog)
    {
        if (report.Period < 1 || report.AssessedCitizens < 0 ||
            report.TotalBasketCost < 0m || report.TotalAvailableCash < 0m ||
            report.TotalAffordableAmount < 0m || report.AverageBasketCost < 0m ||
            report.AverageAffordabilityRatio is < 0m or > 1m ||
            report.CitizensAbleToAffordBasket < 0 || report.CitizensBelowBasket < 0)
            throw new InvalidOperationException("El informe de necesidades contiene valores inválidos.");

        ArgumentNullException.ThrowIfNull(report.Citizens);
        if (report.Citizens.Any(citizen => citizen is null))
            throw new InvalidOperationException("El informe contiene un residente nulo.");
        if (report.Citizens.Count != report.AssessedCitizens ||
            report.CitizensAbleToAffordBasket + report.CitizensBelowBasket != report.AssessedCitizens)
            throw new InvalidOperationException("Los totales del informe de necesidades no coinciden con su detalle.");

        var citizenIds = new HashSet<Guid>();
        foreach (CitizenNeedsAssessment citizen in report.Citizens)
        {
            if (citizen.CitizenId == Guid.Empty || !citizenIds.Add(citizen.CitizenId) ||
                citizen.Age is < 0 or > 120 || citizen.AvailableCash < 0m ||
                citizen.TotalBasketCost < 0m || citizen.AffordableAmount < 0m ||
                citizen.AffordableAmount > citizen.TotalBasketCost ||
                citizen.AffordableAmount > citizen.AvailableCash ||
                citizen.AffordabilityRatio is < 0m or > 1m)
                throw new InvalidOperationException("El detalle individual del informe contiene valores inválidos.");

            ArgumentNullException.ThrowIfNull(citizen.Needs);
            if (citizen.Needs.Any(line => line is null) ||
                citizen.Needs.Count != catalog.Definitions.Count ||
                citizen.Needs.Select(line => line.Type).Distinct().Count() != catalog.Definitions.Count)
                throw new InvalidOperationException("El detalle de necesidades no coincide con el catálogo guardado.");

            decimal remainingCash = citizen.AvailableCash;
            decimal expectedRequired = 0m;
            decimal expectedAffordable = 0m;
            foreach (NeedBasketDefinition definition in catalog.Definitions)
            {
                NeedAffordabilityLine line = citizen.Needs.SingleOrDefault(item => item.Type == definition.Type)
                    ?? throw new InvalidOperationException("Falta una categoría en el informe de necesidades.");
                decimal expectedCost = citizen.Age < 18 ? definition.MinorMonthlyCost : definition.AdultMonthlyCost;
                decimal expectedAmount = Math.Min(remainingCash, expectedCost);
                decimal expectedRatio = expectedCost == 0m ? 1m : expectedAmount / expectedCost;
                if (line.Priority != definition.Priority || line.DisplayName != definition.DisplayName ||
                    line.RequiredCost != expectedCost || line.AffordableAmount != expectedAmount ||
                    line.AffordabilityRatio != expectedRatio)
                    throw new InvalidOperationException("Una línea del informe de necesidades no coincide con el catálogo o el saldo disponible.");

                remainingCash -= expectedAmount;
                expectedRequired = checked(expectedRequired + expectedCost);
                expectedAffordable = checked(expectedAffordable + expectedAmount);
            }

            decimal expectedCitizenRatio = expectedRequired == 0m ? 1m : expectedAffordable / expectedRequired;
            if (citizen.TotalBasketCost != expectedRequired ||
                citizen.AffordableAmount != expectedAffordable ||
                citizen.AffordabilityRatio != expectedCitizenRatio)
                throw new InvalidOperationException("Los totales individuales del informe de necesidades son inconsistentes.");
        }

        decimal totalBasketCost = report.Citizens.Sum(item => item.TotalBasketCost);
        decimal totalAvailableCash = report.Citizens.Sum(item => item.AvailableCash);
        decimal totalAffordableAmount = report.Citizens.Sum(item => item.AffordableAmount);
        decimal averageBasketCost = report.AssessedCitizens == 0 ? 0m : totalBasketCost / report.AssessedCitizens;
        decimal averageAffordability = report.AssessedCitizens == 0 ? 0m : report.Citizens.Average(item => item.AffordabilityRatio);
        int citizensAbleToAfford = report.Citizens.Count(item => item.CanAffordCompleteBasket);
        int citizensBelowBasket = report.Citizens.Count(item => !item.CanAffordCompleteBasket);

        if (report.TotalBasketCost != totalBasketCost ||
            report.TotalAvailableCash != totalAvailableCash ||
            report.TotalAffordableAmount != totalAffordableAmount ||
            report.AverageBasketCost != averageBasketCost ||
            report.AverageAffordabilityRatio != averageAffordability ||
            report.CitizensAbleToAffordBasket != citizensAbleToAfford ||
            report.CitizensBelowBasket != citizensBelowBasket)
            throw new InvalidOperationException("Los indicadores agregados del informe de necesidades no coinciden con el detalle.");
    }
}
