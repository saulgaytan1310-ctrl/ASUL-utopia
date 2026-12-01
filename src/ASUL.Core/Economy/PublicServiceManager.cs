using ASUL.Core.Population;

namespace ASUL.Core.Economy;

/// <summary>Monthly public-service capacity and delivery, constrained by the public budget.</summary>
public sealed class PublicServiceManager
{
    private static readonly PublicServiceType[] AllocationOrder =
    [
        PublicServiceType.Water,
        PublicServiceType.Energy,
        PublicServiceType.BasicHealthcare,
        PublicServiceType.SocialHousing,
        PublicServiceType.Education,
        PublicServiceType.PublicTransport,
        PublicServiceType.Childcare,
        PublicServiceType.Environment
    ];

    private readonly Dictionary<PublicServiceType, PublicServiceCapacity> _capacities = new();

    public IReadOnlyList<PublicServiceCapacity> Capacities => AllocationOrder
        .Select(service => _capacities[service]).ToArray();
    public int LastProcessedPeriod { get; private set; }
    public MonthlyPublicServiceReport? LastReport { get; private set; }

    public PublicServiceManager()
    {
        foreach (PublicServiceType service in AllocationOrder)
            _capacities.Add(service, new PublicServiceCapacity(service, 0, DefaultUnitCost(service)));
    }

    /// <summary>Configures the maximum number of residents served per month and public cost per resident.</summary>
    public void ConfigureCapacity(
        PublicServiceType service, int monthlyCapacity, decimal costPerResident)
    {
        if (!Enum.IsDefined(service))
            throw new ArgumentOutOfRangeException(nameof(service));
        if (monthlyCapacity < 0)
            throw new ArgumentOutOfRangeException(nameof(monthlyCapacity));
        if (costPerResident <= 0m)
            throw new ArgumentOutOfRangeException(nameof(costPerResident));
        if (service == PublicServiceType.Environment && monthlyCapacity != 0)
            throw new NotSupportedException(
                "El medio ambiente se financiará mediante proyectos y restauración, no como una entrega individual por residente.");
        _capacities[service] = new PublicServiceCapacity(service, monthlyCapacity, costPerResident);
    }

    public MonthlyPublicServiceReport DeliverMonthlyServices(
        PopulationManager population, PublicBudgetManager budget, int period)
    {
        ArgumentNullException.ThrowIfNull(population);
        ArgumentNullException.ThrowIfNull(budget);
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (period < LastProcessedPeriod)
            throw new InvalidOperationException("No se puede regresar a un periodo anterior de servicios públicos.");
        if (period == LastProcessedPeriod && LastReport is not null)
            return LastReport;

        var deliveries = new List<PublicServiceDeliveryLine>();
        bool budgetExhaustedAtHigherPriority = false;
        foreach (PublicServiceType service in AllocationOrder)
        {
            Citizen[] eligible = GetEligibleResidents(population, service);
            PublicServiceCapacity plan = _capacities[service];
            int targetCapacity = Math.Min(plan.MonthlyCapacity, eligible.Length);
            var served = new List<Guid>();
            decimal totalCost = 0m;

            if (!budgetExhaustedAtHigherPriority &&
                service != PublicServiceType.Environment && targetCapacity > 0)
            {
                // Rotate the first resident each month to avoid a permanent advantage by list order.
                int start = (period - 1) % eligible.Length;
                Citizen[] rotated = eligible.Skip(start).Concat(eligible.Take(start)).ToArray();
                foreach (Citizen citizen in rotated.Take(targetCapacity))
                {
                    if (!budget.Spend(service, plan.CostPerResident))
                    {
                        budgetExhaustedAtHigherPriority = true;
                        break;
                    }
                    served.Add(citizen.Id);
                    totalCost = checked(totalCost + plan.CostPerResident);
                }
            }

            deliveries.Add(new PublicServiceDeliveryLine(
                service, eligible.Length, served.Count, plan.CostPerResident,
                totalCost, served));
        }

        LastProcessedPeriod = period;
        LastReport = new MonthlyPublicServiceReport(
            period, population.TotalPopulation, deliveries);
        return LastReport;
    }

    public void RestoreState(
        int lastProcessedPeriod,
        MonthlyPublicServiceReport? lastReport,
        IEnumerable<PublicServiceCapacity> capacities)
    {
        if (lastProcessedPeriod < 0)
            throw new ArgumentOutOfRangeException(nameof(lastProcessedPeriod));
        ArgumentNullException.ThrowIfNull(capacities);
        PublicServiceCapacity[] items = capacities.ToArray();
        if (items.Length != AllocationOrder.Length ||
            items.Any(item => item is null || !Enum.IsDefined(item.Service) ||
                item.MonthlyCapacity < 0 || item.CostPerResident <= 0m ||
                (item.Service == PublicServiceType.Environment && item.MonthlyCapacity != 0)) ||
            items.Select(item => item.Service).Distinct().Count() != AllocationOrder.Length)
            throw new InvalidOperationException("La configuración de servicios públicos guardada es inválida.");

        if ((lastProcessedPeriod == 0) != (lastReport is null))
            throw new InvalidOperationException("El periodo y el informe de servicios públicos no son coherentes.");
        if (lastReport is not null)
        {
            ValidateReport(lastReport);
            if (lastReport.Period != lastProcessedPeriod)
                throw new InvalidOperationException("El periodo del informe de servicios no coincide con el periodo procesado.");
        }

        _capacities.Clear();
        foreach (PublicServiceCapacity item in items)
            _capacities.Add(item.Service, item);
        LastProcessedPeriod = lastProcessedPeriod;
        LastReport = lastReport;
    }

    private static Citizen[] GetEligibleResidents(PopulationManager population, PublicServiceType service)
    {
        IEnumerable<Citizen> residents = service switch
        {
            PublicServiceType.Education => population.Citizens.Where(c => c.Age is >= 5 and <= 22),
            PublicServiceType.Childcare => population.Citizens.Where(c => c.Age < 6),
            PublicServiceType.Environment => [],
            _ => population.Citizens
        };
        return residents.ToArray();
    }

    private static decimal DefaultUnitCost(PublicServiceType service) => service switch
    {
        PublicServiceType.Water => 120m,
        PublicServiceType.Energy => 160m,
        PublicServiceType.PublicTransport => 90m,
        PublicServiceType.BasicHealthcare => 250m,
        PublicServiceType.SocialHousing => 600m,
        PublicServiceType.Education => 180m,
        PublicServiceType.Childcare => 220m,
        PublicServiceType.Environment => 100m,
        _ => throw new ArgumentOutOfRangeException(nameof(service))
    };

    private static void ValidateReport(MonthlyPublicServiceReport report)
    {
        if (report.Period < 1 || report.PopulationCount < 0)
            throw new InvalidOperationException("El informe de servicios públicos contiene valores inválidos.");
        ArgumentNullException.ThrowIfNull(report.Deliveries);
        if (report.Deliveries.Count != AllocationOrder.Length ||
            report.Deliveries.Any(item => item is null) ||
            report.Deliveries.Select(item => item.Service).Distinct().Count() != AllocationOrder.Length)
            throw new InvalidOperationException("El informe debe incluir exactamente un registro por servicio.");

        foreach (PublicServiceDeliveryLine line in report.Deliveries)
        {
            if (!Enum.IsDefined(line.Service) || line.ResidentsDemanding < 0 ||
                line.ResidentsDemanding > report.PopulationCount ||
                line.ResidentsServed < 0 || line.ResidentsServed > line.ResidentsDemanding ||
                line.CostPerResident <= 0m || line.TotalCost < 0m ||
                (line.Service == PublicServiceType.Environment &&
                    (line.ResidentsDemanding != 0 || line.ResidentsServed != 0 || line.TotalCost != 0m)))
                throw new InvalidOperationException("Una entrega de servicio contiene valores inválidos.");
            ArgumentNullException.ThrowIfNull(line.ServedCitizenIds);
            if (line.ServedCitizenIds.Count != line.ResidentsServed ||
                line.ServedCitizenIds.Any(id => id == Guid.Empty) ||
                line.ServedCitizenIds.Distinct().Count() != line.ResidentsServed ||
                line.TotalCost != checked(line.ResidentsServed * line.CostPerResident))
                throw new InvalidOperationException("Los beneficiarios o costes del servicio no coinciden con el informe.");
        }
    }
}

public sealed record PublicServiceCapacity(
    PublicServiceType Service, int MonthlyCapacity, decimal CostPerResident);

public sealed record PublicServiceDeliveryLine(
    PublicServiceType Service,
    int ResidentsDemanding,
    int ResidentsServed,
    decimal CostPerResident,
    decimal TotalCost,
    IReadOnlyList<Guid> ServedCitizenIds);

public sealed record MonthlyPublicServiceReport(
    int Period, int PopulationCount, IReadOnlyList<PublicServiceDeliveryLine> Deliveries)
{
    public decimal TotalCost => Deliveries.Sum(item => item.TotalCost);
    public int TotalServiceSlotsDelivered => Deliveries.Sum(item => item.ResidentsServed);

    public bool HasAccess(Guid citizenId, PublicServiceType service) =>
        Deliveries.Any(line => line.Service == service && line.ServedCitizenIds.Contains(citizenId));

    public int ServedCount(PublicServiceType service) =>
        Deliveries.FirstOrDefault(line => line.Service == service)?.ResidentsServed ?? 0;
}
