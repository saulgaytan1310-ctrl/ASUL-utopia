using System.Security.Cryptography;
using System.Text;
using ASUL.Core.Economy;
using ASUL.Core.Population;
using ASUL.Core.Society;
using ASUL.Core.Needs;
using ASUL.Core.Statistics;
using ASUL.Core.Households;
using ASUL.Core.Democracy;
using ASUL.Core.Accountability;
using ASUL.Core.CivicWork;
using ASUL.Core.Competition;
using ASUL.Core.Environment;
using ASUL.Core.Justice;
using ASUL.Core.Institutions;
using ASUL.Core.Technology;

namespace ASUL.Core.Simulation;

public sealed class SimulationEngine
{
    private readonly Random _random;
    private readonly int _seed;

    public int CurrentDay { get; private set; }
    public int LastDemographicAgingDay { get; private set; }
    public bool IsRunning { get; private set; }
    public PopulationManager Population { get; }
    public NeighborhoodManager Neighborhoods { get; }
    public EconomyManager Economy { get; }
    public OrganizationManager Organizations { get; }
    public LaborMarket LaborMarket { get; }
    public Marketplace Marketplace { get; }
    public PublicBudgetManager PublicBudget { get; }
    public BasicNeedsManager BasicNeeds { get; private set; }
    public PublicServiceManager PublicServices { get; }
    public NeedsConsumptionManager Consumption { get; }
    public SimulationHistory History { get; }
    public HouseholdManager Households { get; }
    public HousingManager Housing { get; }
    public DemocracyManager Democracy { get; }
    public PublicAccountabilityManager Accountability { get; }
    public CommunityServiceManager CommunityWork { get; }
    public CompetitionManager Competition { get; }
    public EnvironmentalManager Environment { get; }
    public JusticeSystem FormalJustice { get; }
    public JusticeManager RestorativeJustice { get; }
    public ScienceCouncilManager ScienceCouncil { get; }
    public BioethicsManager Bioethics { get; }
    public GenderEqualityManager GenderEquality { get; }
    public PublicSpacePermitManager PublicSpacePermits { get; }
    public ConstitutionalCourtManager ConstitutionalCourt { get; }
    public AIRegistry AI { get; }
    public AuditWorkflowManager AuditWorkflow { get; }
    public MonthlyEconomyReport? LastMonthlyReport { get; private set; }
    public MonthlyPublicServiceReport? LastPublicServiceReport => PublicServices.LastReport;
    public MonthlyConsumptionReport? LastConsumptionReport => Consumption.LastReport;

    public SimulationEngine(int seed = 12345, int initialPopulation = 100, decimal basicIncomeAmount = 500m)
        : this(seed, basicIncomeAmount, initialize: false)
    {
        if (initialPopulation < 0)
            throw new ArgumentOutOfRangeException(nameof(initialPopulation));
        InitializeWorld(initialPopulation);
    }

    private SimulationEngine(int seed, decimal basicIncomeAmount, bool initialize)
    {
        _seed = seed;
        _random = new Random(seed);
        Population = new PopulationManager();
        Neighborhoods = new NeighborhoodManager();
        Economy = new EconomyManager(basicIncomeAmount);
        Organizations = new OrganizationManager();
        LaborMarket = new LaborMarket();
        Marketplace = new Marketplace();
        PublicBudget = new PublicBudgetManager();
        BasicNeeds = new BasicNeedsManager();
        PublicServices = new PublicServiceManager();
        Consumption = new NeedsConsumptionManager();
        History = new SimulationHistory();
        Households = new HouseholdManager();
        Housing = new HousingManager();
        Democracy = new DemocracyManager();
        Accountability = new PublicAccountabilityManager();
        CommunityWork = new CommunityServiceManager();
        Competition = new CompetitionManager();
        Environment = new EnvironmentalManager();
        FormalJustice = new JusticeSystem();
        RestorativeJustice = new JusticeManager();
        ScienceCouncil = new ScienceCouncilManager();
        Bioethics = new BioethicsManager();
        GenderEquality = new GenderEqualityManager();
        PublicSpacePermits = new PublicSpacePermitManager();
        ConstitutionalCourt = new ConstitutionalCourtManager();
        AI = new AIRegistry();
        AuditWorkflow = new AuditWorkflowManager();
        if (initialize)
            InitializeWorld(100);
    }

    private void InitializeWorld(int populationCount)
    {
        string[] neighborhoodNames = ["Barrio Norte", "Barrio Centro", "Barrio Sur"];
        foreach (string name in neighborhoodNames)
        {
            Neighborhoods.AddNeighborhood(new Neighborhood(DeterministicGuid($"neighborhood:{name}"), name));
            // The initial stock is communal housing capacity, not assigned households or assumed family ties.
            for (int unit = 0; unit < 10; unit++)
                Housing.Register(new Dwelling($"Vivienda {unit + 1:00} · {name}", name, DwellingTenure.Community, 4,
                    DeterministicGuid($"dwelling:{name}:{unit}")));
        }

        string[] names = ["Alex", "Sam", "Andrea", "Daniel", "María", "Luis", "Sofía", "Diego", "Valeria", "Carlos", "Elena", "Miguel"];
        string[] occupations = ["Agricultura", "Educación", "Salud", "Ciencia", "Comercio", "Arte", "Mantenimiento", "Administración"];

        for (int i = 0; i < populationCount; i++)
        {
            int age = _random.Next(1, 81);
            string occupation = age < 18 ? "Estudiante" : occupations[_random.Next(occupations.Length)];
            decimal money = age < 18 ? 0m : _random.Next(100, 1001);
            decimal monthlyIncome = age < 18 ? 0m : _random.Next(8_000, 20_001);
            string name = names[_random.Next(names.Length)];
            var citizen = new Citizen(name, age, occupation, money, monthlyIncome, DeterministicGuid($"citizen:{i}"));
            Population.AddCitizen(citizen);
            Neighborhood neighborhood = Neighborhoods.Neighborhoods[i % Neighborhoods.TotalNeighborhoods];
            Neighborhoods.AssignCitizen(neighborhood.Id, citizen);
        }
    }

    private Guid DeterministicGuid(string value)
    {
        byte[] hash = SHA256.HashData(Encoding.UTF8.GetBytes($"ASUL:{_seed}:{value}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    public void Start() => IsRunning = true;
    public void Pause() => IsRunning = false;

    public void AdvanceDay()
    {
        if (!IsRunning)
            return;
        CurrentDay++;
        Accountability.CloseExpiredOfficials(CurrentDay / 30);
        PublicSpacePermits.ProcessExpiredRequests(CurrentDay);
        if (CurrentDay % 360 == 0 && CurrentDay > LastDemographicAgingDay)
        {
            foreach (Citizen citizen in Population.Citizens) citizen.AdvanceOneYear();
            LastDemographicAgingDay = CurrentDay;
        }
        if (CurrentDay % 30 == 0)
        {
            int period = CurrentDay / 30;
            MonthlyEconomyReport economyReport = Economy.ProcessMonthlyCycle(
                Population, period, LaborMarket, Organizations);
            LastMonthlyReport = economyReport;
            MonthlyPublicServiceReport serviceReport =
                PublicServices.DeliverMonthlyServices(Population, PublicBudget, period);
            MonthlyNeedsReport affordabilityReport = BasicNeeds.Assess(Population, period);
            MonthlyConsumptionReport consumptionReport = Consumption.ProcessMonthlyConsumption(
                Population, BasicNeeds.Catalog, Marketplace, Organizations,
                serviceReport, period);

            History.Add(new MonthlySimulationRecord(
                period,
                CurrentDay,
                Population.TotalPopulation,
                LaborMarket.ActiveEmploymentCount,
                LaborMarket.UnemployedWorkingAgeCount(Population),
                Population.AverageHealth,
                Population.AverageHappiness,
                affordabilityReport.AverageAffordabilityRatio,
                consumptionReport.AverageFulfillmentRatio,
                consumptionReport.FullySatisfiedCitizens,
                consumptionReport.CitizensWithUnmetNeeds,
                consumptionReport.TotalUnmetNeedUnits,
                serviceReport.TotalServiceSlotsDelivered,
                serviceReport.TotalCost,
                consumptionReport.TotalMarketSpending,
                Marketplace.Transactions.Where(item => item.Period == period).Sum(item => item.TotalPrice),
                economyReport.TaxesCollected,
                economyReport.PayrollPaid,
                economyReport.OutstandingWageArrears,
                economyReport.BasicIncomeDistributed,
                Economy.TreasuryBalance,
                PublicBudget.AvailableBalance,
                Organizations.TotalOrganizations,
                Organizations.Organizations.Sum(item => item.CashBalance),
                Organizations.Organizations.Sum(item => item.Inventory.Values.Sum())));
        }
    }

    public bool DistributeBasicIncome() => Economy.DistributeBasicIncome(Population);

    public NeighborhoodElectionSession OpenNeighborhoodElection(Guid neighborhoodId, IEnumerable<Guid> candidateIds, bool reElectionAuthorized = false)
    {
        Neighborhood neighborhood = Neighborhoods.FindNeighborhood(neighborhoodId) ?? throw new KeyNotFoundException("No se encontró el barrio.");
        return Democracy.OpenNeighborhoodElection(neighborhood, candidateIds, CurrentDay / 30, reElectionAuthorized);
    }

    public NeighborhoodElectionSession CastNeighborhoodBallot(Guid sessionId, Guid voterId, Guid? candidateId) =>
        Democracy.CastNeighborhoodBallot(sessionId, voterId, candidateId);

    public ElectionResult CloseNeighborhoodElection(Guid sessionId, decimal monthlySalary, decimal lowestPublicWage)
    {
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        ElectionResult result = Democracy.CloseNeighborhoodElection(sessionId);
        ReplaceOfficial(result.WinnerId, "Representante vecinal", monthlySalary, lowestPublicWage, 24);
        return result;
    }

    public ElectionResult ElectNeighborhoodRepresentative(Guid neighborhoodId, IEnumerable<Guid> candidateIds,
        IReadOnlyDictionary<Guid, Guid?> ballots, bool reElectionAuthorized, decimal monthlySalary, decimal lowestPublicWage)
    {
        int month = CurrentDay / 30;
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        Neighborhood neighborhood = Neighborhoods.FindNeighborhood(neighborhoodId) ?? throw new KeyNotFoundException("No se encontró el barrio.");
        ElectionResult result = Democracy.ElectNeighborhoodRepresentative(neighborhood, candidateIds, ballots, month, reElectionAuthorized);
        ReplaceOfficial(result.WinnerId, "Representante vecinal", monthlySalary, lowestPublicWage, 24);
        return result;
    }

    public void RevokeNeighborhoodRepresentative(Guid neighborhoodId, Guid representativeId, int votesFor, int votesAgainst)
    {
        int month = CurrentDay / 30;
        Democracy.RevokeNeighborhoodRepresentative(neighborhoodId, representativeId, month, votesFor, votesAgainst);
        if (Accountability.Officials.Any(o => o.CitizenId == representativeId && o.Office == "Representante vecinal" && o.Status == OfficialStatus.Active))
            Accountability.RemoveFromOffice(representativeId, month, "Revocación aprobada por la asamblea de barrio.");
    }

    public IReadOnlyList<Mandate> FormCongress(IReadOnlyDictionary<Guid, Guid?> ballots, bool communityAllowsReelection,
        decimal monthlySalary, decimal lowestPublicWage)
    {
        int month = CurrentDay / 30;
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        IReadOnlyList<Mandate> elected = Democracy.FormCongress(month, ballots, communityAllowsReelection);
        foreach (Mandate mandate in elected)
            ReplaceOfficial(mandate.CitizenId, "Congresista", monthlySalary, lowestPublicWage, 24);
        return elected;
    }

    public IReadOnlyList<ExecutiveCouncilMember> ElectExecutiveCouncil(IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> ballots,
        decimal monthlySalary, decimal lowestPublicWage)
    {
        int month = CurrentDay / 30;
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        ArgumentNullException.ThrowIfNull(ballots);
        if (ballots.Values.Any(choices => choices is null))
            throw new InvalidOperationException("Todas las papeletas deben contener una lista de candidaturas o una abstención vacía.");
        Guid[] candidates = ballots.Values.SelectMany(choices => choices).Distinct().ToArray();
        if (candidates.Any(id => Population.FindCitizen(id) is null))
            throw new InvalidOperationException("Las candidaturas al Consejo Ejecutivo deben ser residentes actuales.");
        if (candidates.Any(id => Accountability.Officials.Any(o => o.CitizenId == id && o.Status == OfficialStatus.Active && o.Office != "Consejo Ejecutivo")))
            throw new InvalidOperationException("Una candidatura no puede mantener simultáneamente otro cargo público activo.");
        IReadOnlyList<ExecutiveCouncilMember> elected = Democracy.ElectExecutiveCouncil(month, ballots);
        foreach (ExecutiveCouncilMember member in elected)
            ReplaceOfficial(member.CitizenId, "Consejo Ejecutivo", monthlySalary, lowestPublicWage, 24);
        return elected;
    }

    public IReadOnlyList<ComptrollerMember> DrawInitialComptrollership(IEnumerable<Guid> volunteers,
        decimal monthlySalary, decimal lowestPublicWage)
    {
        int month = CurrentDay / 30;
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        Guid[] candidates = volunteers.Distinct().ToArray();
        if (candidates.Any(id => Population.FindCitizen(id) is null))
            throw new InvalidOperationException("Toda persona voluntaria debe ser residente.");
        candidates = candidates.Where(id => !Accountability.Officials.Any(o => o.CitizenId == id && o.Status == OfficialStatus.Active)).ToArray();
        if (candidates.Length < 7)
            throw new InvalidOperationException("Se requieren al menos siete voluntarios residentes sin otro cargo público activo.");
        IReadOnlyList<ComptrollerMember> selected = Democracy.DrawInitialStaggeredComptrollership(candidates, month, _random);
        foreach (ComptrollerMember member in selected)
            Accountability.RegisterOfficial(member.CitizenId, "Contralor ciudadano", monthlySalary, lowestPublicWage, member.StartMonth, member.EndMonth - member.StartMonth);
        return selected;
    }

    public IReadOnlyList<ComptrollerMember> DrawComptrollership(IEnumerable<Guid> volunteers,
        decimal monthlySalary, decimal lowestPublicWage)
    {
        ArgumentNullException.ThrowIfNull(volunteers);
        int month = CurrentDay / 30;
        ValidatePublicSalary(monthlySalary, lowestPublicWage);
        Guid[] candidates = volunteers.Distinct().ToArray();
        if (candidates.Any(id => Population.FindCitizen(id) is null))
            throw new InvalidOperationException("Toda persona voluntaria debe ser residente.");
        candidates = candidates.Where(id => !Accountability.Officials.Any(o => o.CitizenId == id && o.Status == OfficialStatus.Active)).ToArray();
        if (Democracy.Comptrollership.Count == 0)
            return DrawInitialComptrollership(candidates, monthlySalary, lowestPublicWage);

        IReadOnlyList<ComptrollerMember> selected = Democracy.DrawComptrollership(candidates, month, _random);
        foreach (ComptrollerMember member in selected.Where(m => m.StartMonth == month &&
                     !Accountability.Officials.Any(o => o.CitizenId == m.CitizenId && o.Status == OfficialStatus.Active)))
            Accountability.RegisterOfficial(member.CitizenId, "Contralor ciudadano", monthlySalary, lowestPublicWage,
                member.StartMonth, member.EndMonth - member.StartMonth);
        return selected;
    }

    private void ReplaceOfficial(Guid citizenId, string office, decimal salary, decimal lowestWage, int termMonths)
    {
        if (Population.FindCitizen(citizenId) is null) throw new InvalidOperationException("El cargo debe recaer en una persona residente.");
        int month = CurrentDay / 30;
        foreach (PublicOfficial existing in Accountability.Officials.Where(o => o.CitizenId == citizenId && o.Status == OfficialStatus.Active).ToArray())
            Accountability.RemoveFromOffice(citizenId, month, $"Sustitución institucional para asumir el cargo: {office}.");
        Accountability.RegisterOfficial(citizenId, office, salary, lowestWage, month, termMonths);
    }

    private static void ValidatePublicSalary(decimal salary, decimal lowestWage)
    {
        if (salary < 0m || lowestWage <= 0m || salary > checked(lowestWage * 5m))
            throw new InvalidOperationException("El sueldo debe respetar el límite constitucional de cinco veces el sueldo público más bajo.");
    }

    public OversightBill RecordCongressBillVote(Guid billId, int yes, int no, int abstentions) =>
        Democracy.RecordCongressVote(billId, CurrentDay / 30, yes, no, abstentions);

    public OversightBill RecordNeighborhoodBillVote(Guid billId, Guid neighborhoodId, AssemblyVoteSummary vote)
    {
        Neighborhood neighborhood = Neighborhoods.FindNeighborhood(neighborhoodId)
            ?? throw new KeyNotFoundException("No se encontró el barrio que intenta votar.");
        if (vote.Total > neighborhood.Citizens.Count)
            throw new InvalidOperationException("El total de votos no puede superar el padrón del barrio.");
        return Democracy.RecordNeighborhoodVote(billId, neighborhoodId, vote, Neighborhoods.TotalNeighborhoods);
    }

    public ScienceAdvisor RegisterScienceAdvisor(Guid citizenId, string specialty)
    {
        if (Population.FindCitizen(citizenId) is null) throw new InvalidOperationException("La persona asesora debe ser residente.");
        return ScienceCouncil.RegisterAdvisor(citizenId, specialty, CurrentDay / 30);
    }

    public bool RegisterAISystem(AISystemRecord system, out string reason)
    {
        ArgumentNullException.ThrowIfNull(system);
        if (system.ResponsiblePersonId != Guid.Empty && Population.FindCitizen(system.ResponsiblePersonId) is null)
        {
            reason = "La persona responsable debe ser residente.";
            return false;
        }
        return AI.TryRegister(system with { RegisteredMonth = CurrentDay / 30 }, out reason);
    }

    public Household CreateHousehold(string name, IEnumerable<Guid> residentIds, Guid? dwellingId = null)
    {
        ArgumentNullException.ThrowIfNull(residentIds);
        Guid[] members = residentIds.Distinct().ToArray();
        if (members.Length == 0 || members.Any(id => Population.FindCitizen(id) is null || Households.FindHouseholdForResident(id) is not null))
            throw new InvalidOperationException("Cada hogar necesita al menos un residente existente que no pertenezca a otro hogar.");
        Household household = Households.Create(name);
        try
        {
            foreach (Guid memberId in members) Households.AddResident(household.Id, Population.FindCitizen(memberId)!, Population);
            if (dwellingId.HasValue && !Housing.AssignHousehold(household, dwellingId.Value))
                throw new InvalidOperationException("La vivienda seleccionada no tiene capacidad suficiente.");
            return household;
        }
        catch
        {
            if (Housing.FindDwellingForHousehold(household.Id) is not null) Housing.RemoveHousehold(household);
            Households.RemoveHousehold(household.Id);
            throw;
        }
    }

    public void AddResidentToHousehold(Guid householdId, Guid citizenId)
    {
        Citizen citizen = Population.FindCitizen(citizenId) ?? throw new KeyNotFoundException("No se encontró el residente.");
        Household household = Households.Find(householdId) ?? throw new KeyNotFoundException("No se encontró el hogar.");
        Dwelling? dwelling = Housing.FindDwellingForHousehold(householdId);
        if (dwelling is not null) Housing.RemoveHousehold(household);
        bool added = false;
        try
        {
            Households.AddResident(householdId, citizen, Population);
            added = true;
            if (dwelling is not null && !Housing.AssignHousehold(household, dwelling.Id))
                throw new InvalidOperationException("La vivienda no tiene capacidad suficiente para el nuevo integrante.");
        }
        catch
        {
            if (added) Households.RemoveResident(citizenId);
            if (dwelling is not null) Housing.AssignHousehold(household, dwelling.Id);
            throw;
        }
    }

    public void RemoveResidentFromHousehold(Guid citizenId)
    {
        Household? household = Households.FindHouseholdForResident(citizenId);
        if (household is null) return;
        Dwelling? dwelling = Housing.FindDwellingForHousehold(household.Id);
        if (dwelling is not null) Housing.RemoveHousehold(household);
        Households.RemoveResident(citizenId);
        if (household.MemberCount == 0) Households.RemoveHousehold(household.Id);
        else if (dwelling is not null) Housing.AssignHousehold(household, dwelling.Id);
    }

    public bool RemoveCitizen(Guid citizenId)
    {
        if (Population.FindCitizen(citizenId) is null)
            return false;
        LaborMarket.EnsureCitizenCanLeave(citizenId);
        int currentMonth = CurrentDay / 30;
        if (Democracy.Mandates.Any(m => m.CitizenId == citizenId && m.IsActiveAt(currentMonth)) ||
            Accountability.Officials.Any(o => o.CitizenId == citizenId && o.EndMonth > currentMonth && o.Status is not (OfficialStatus.Removed or OfficialStatus.Disqualified)) ||
            FormalJustice.Proceedings.Any(p => p.Status is not (FormalProceedingStatus.Closed or FormalProceedingStatus.Acquitted) &&
                (p.DefendantId == citizenId || p.ProsecutorId == citizenId || p.PublicDefenderId == citizenId || p.JudgeIds.Contains(citizenId) || p.JurorIds.Contains(citizenId) || p.VictimIds.Contains(citizenId))) ||
            RestorativeJustice.Cases.Any(c => (c.Status is JusticeCaseStatus.Open or JusticeCaseStatus.RestorativeProcess) && c.RequiredParties.Contains(citizenId)) ||
            Bioethics.Reviews.Any(r => r.Status == BioethicsStatus.Submitted && r.ResponsibleHumanDecisionMaker == citizenId) ||
            AI.Systems.Any(system => system.ResponsiblePersonId == citizenId) ||
            AuditWorkflow.Assignments.Any(a => a.Status != AuditAssignmentStatus.Closed && (a.AuditorIds.Contains(citizenId))) ||
            AuditWorkflow.ExternalSamples.Any(s => !s.ReviewedMonth.HasValue && s.ExternalAuditorId == citizenId))
            throw new InvalidOperationException("No se puede retirar a una persona con un mandato, cargo público, responsabilidad institucional activa o proceso judicial vigente.");

        // Scientific advisors may leave the city; their published work remains historical and attributed.
        if (ScienceCouncil.Advisors.Any(a => a.CitizenId == citizenId && a.IsActive))
            ScienceCouncil.RemoveAdvisor(citizenId);

        Household? household = Households.FindHouseholdForResident(citizenId);
        Dwelling? dwelling = household is null ? null : Housing.FindDwellingForHousehold(household.Id);
        if (household is not null && dwelling is not null) Housing.RemoveHousehold(household);
        if (household is not null)
        {
            Households.RemoveResident(citizenId);
            if (household.MemberCount == 0) Households.RemoveHousehold(household.Id);
            else if (dwelling is not null) Housing.AssignHousehold(household, dwelling.Id);
        }
        CommunityWork.Remove(citizenId);
        Neighborhoods.RemoveCitizen(citizenId);
        return Population.RemoveCitizen(citizenId);
    }

    public SimulationSnapshot CreateSnapshot()
    {
        var citizenSnapshots = Population.Citizens.Select(c =>
        {
            Neighborhood neighborhood = Neighborhoods.FindNeighborhoodForCitizen(c.Id)
                ?? throw new InvalidOperationException($"El ciudadano {c.Id} no está asignado a un barrio.");
            return new CitizenSnapshot(c.Id, c.Name, c.Age, c.Occupation, c.Money,
                c.MonthlyIncome, c.Health, c.Happiness, c.TaxDebt, c.LastIncomePeriod,
                c.LastTaxPeriod, neighborhood.Id)
            {
                EmployerOrganizationId = c.EmployerOrganizationId,
                EmploymentIncomeThisPeriod = c.EmploymentIncomeThisPeriod,
                EmploymentIncomePeriod = c.EmploymentIncomePeriod,
                IsStudent = c.IsStudent,
                HasCareResponsibilities = c.HasCareResponsibilities,
                HasDisability = c.HasDisability,
                IsIll = c.IsIll
            };
        }).ToArray();

        var neighborhoodSnapshots = Neighborhoods.Neighborhoods
            .Select(n => new NeighborhoodSnapshot(n.Id, n.Name)).ToArray();

        var organizationSnapshots = Organizations.Organizations.Select(o =>
            new OrganizationSnapshot(
                o.Id, o.Name, o.Type, o.CashBalance, o.CapitalContributed,
                o.TotalRevenue, o.TotalExpenses, o.TotalWagesPaid,
                o.TotalUnitsProduced, o.TotalUnitsSold,
                o.Inventory.Select(item => new InventoryEntry(item.Key, item.Value)).ToArray()))
            .ToArray();

        var contractSnapshots = LaborMarket.Contracts.Select(c =>
            new EmploymentContractSnapshot(
                c.Id, c.CitizenId, c.OrganizationId, c.MonthlySalary,
                c.WeeklyHours, c.StartPeriod, c.EndPeriod, c.IsActive,
                c.SalaryArrears, c.LastProcessedPeriod))
            .ToArray();

        var publicBudgetSnapshot = new PublicBudgetSnapshot(
            PublicBudget.AvailableBalance,
            PublicBudget.TotalReceived,
            PublicBudget.TotalSpent,
            PublicBudget.SpendingByService
                .Select(item => new ServiceSpendingSnapshot(item.Key, item.Value)).ToArray());

        return new SimulationSnapshot(
            5, _seed, CurrentDay, Economy.BasicIncomeAmount,
            Economy.TreasuryBalance, citizenSnapshots, neighborhoodSnapshots)
        {
            LastProcessedEconomicPeriod = Economy.LastProcessedPeriod,
            LastMonthlyReport = LastMonthlyReport,
            Organizations = organizationSnapshots,
            EmploymentContracts = contractSnapshots,
            MarketTransactions = Marketplace.Transactions.ToArray(),
            PublicBudget = publicBudgetSnapshot,
            LastNeedsAssessmentPeriod = BasicNeeds.LastProcessedPeriod,
            LastNeedsReport = BasicNeeds.LastReport,
            BasicNeedsDefinitions = BasicNeeds.Catalog.Definitions.ToArray(),
            MarketOffers = Marketplace.Offers.ToArray(),
            PublicServiceCapacities = PublicServices.Capacities.ToArray(),
            PublicServicesLastProcessedPeriod = PublicServices.LastProcessedPeriod,
            LastPublicServiceReport = PublicServices.LastReport,
            ConsumptionLastProcessedPeriod = Consumption.LastProcessedPeriod,
            LastConsumptionReport = Consumption.LastReport,
            MonthlyHistory = History.Records.ToArray(),
            LastDemographicAgingDay = LastDemographicAgingDay,
            Households = Households.CreateSnapshot(),
            Housing = Housing.CreateSnapshot(),
            Democracy = Democracy.CreateSnapshot(),
            Accountability = Accountability.CreateSnapshot(),
            CommunityWork = CommunityWork.CreateSnapshot(),
            Competition = Competition.CreateSnapshot(),
            Environment = Environment.CreateSnapshot(),
            FormalJustice = FormalJustice.CreateSnapshot(),
            RestorativeJustice = RestorativeJustice.CreateSnapshot(),
            ScienceCouncil = ScienceCouncil.CreateSnapshot(),
            Bioethics = Bioethics.CreateSnapshot(),
            GenderEquality = GenderEquality.CreateSnapshot(),
            PublicSpacePermits = PublicSpacePermits.CreateSnapshot(),
            ConstitutionalCourt = ConstitutionalCourt.CreateSnapshot(),
            AIRegistry = AI.CreateSnapshot(),
            AuditWorkflow = AuditWorkflow.CreateSnapshot()
        };
    }

    public static SimulationEngine FromSnapshot(SimulationSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.SchemaVersion is not (1 or 2 or 3 or 4 or 5))
            throw new InvalidOperationException($"Versión de guardado no compatible: {snapshot.SchemaVersion}.");
        if (snapshot.CurrentDay < 0 || snapshot.BasicIncomeAmount <= 0m || snapshot.TreasuryBalance < 0m)
            throw new InvalidOperationException("El archivo de guardado contiene valores inválidos.");

        var engine = new SimulationEngine(snapshot.Seed, snapshot.BasicIncomeAmount, initialize: false)
        {
            CurrentDay = snapshot.CurrentDay,
            // Older saves did not age residents. Do not retroactively alter their ages during migration.
            LastDemographicAgingDay = snapshot.SchemaVersion >= 5
                ? snapshot.LastDemographicAgingDay
                : (snapshot.CurrentDay / 360) * 360,
            IsRunning = false,
            LastMonthlyReport = snapshot.LastMonthlyReport
        };

        foreach (NeighborhoodSnapshot neighborhoodData in snapshot.Neighborhoods)
            engine.Neighborhoods.AddNeighborhood(new Neighborhood(neighborhoodData.Id, neighborhoodData.Name));

        foreach (CitizenSnapshot citizenData in snapshot.Citizens)
        {
            var citizen = new Citizen(citizenData.Name, citizenData.Age, citizenData.Occupation,
                citizenData.Money, citizenData.MonthlyIncome, citizenData.Id);
            citizen.RestoreState(
                citizenData.Health, citizenData.Happiness, citizenData.TaxDebt,
                citizenData.LastIncomePeriod, citizenData.LastTaxPeriod,
                citizenData.EmployerOrganizationId, citizenData.EmploymentIncomeThisPeriod,
                citizenData.EmploymentIncomePeriod,
                citizenData.IsStudent, citizenData.HasCareResponsibilities,
                citizenData.HasDisability, citizenData.IsIll);
            engine.Population.AddCitizen(citizen);
            engine.Neighborhoods.AssignCitizen(citizenData.NeighborhoodId, citizen);
        }

        if (snapshot.SchemaVersion >= 2)
        {
            foreach (OrganizationSnapshot organizationData in snapshot.Organizations)
            {
                var organization = new EconomicOrganization(
                    organizationData.Name, organizationData.Type, 0m, organizationData.Id);
                organization.RestoreAccounting(
                    organizationData.CashBalance, organizationData.CapitalContributed,
                    organizationData.TotalRevenue, organizationData.TotalExpenses,
                    organizationData.TotalWagesPaid, organizationData.TotalUnitsProduced,
                    organizationData.TotalUnitsSold, organizationData.Inventory);
                engine.Organizations.AddOrganization(organization);
            }

            foreach (EmploymentContractSnapshot contractData in snapshot.EmploymentContracts)
            {
                var contract = new EmploymentContract(
                    contractData.CitizenId, contractData.OrganizationId,
                    contractData.MonthlySalary, contractData.WeeklyHours,
                    contractData.StartPeriod, contractData.Id);
                contract.RestoreState(
                    contractData.IsActive, contractData.SalaryArrears,
                    contractData.LastProcessedPeriod, contractData.EndPeriod);
                engine.LaborMarket.RestoreContract(contract, engine.Population, engine.Organizations);
            }

            // Market transactions are historical records. A buyer may later leave
            // the simulated population, so the ledger must not require an active
            // citizen record to preserve a completed purchase.
            engine.Marketplace.RestoreTransactions(snapshot.MarketTransactions);
            if (snapshot.SchemaVersion >= 4)
                engine.Marketplace.RestoreOffers(snapshot.MarketOffers, engine.Organizations);
            PublicBudgetSnapshot budget = snapshot.PublicBudget;
            engine.PublicBudget.RestoreState(
                budget.AvailableBalance, budget.TotalReceived,
                budget.TotalSpent, budget.Spending);
        }

        int lastPeriod = snapshot.LastProcessedEconomicPeriod;
        if (snapshot.SchemaVersion == 1)
            lastPeriod = snapshot.CurrentDay / 30;
        engine.Economy.RestoreTreasuryBalance(snapshot.TreasuryBalance, lastPeriod);

        if (snapshot.SchemaVersion >= 3)
        {
            if ((snapshot.SchemaVersion == 3 && snapshot.LastNeedsAssessmentPeriod != lastPeriod) ||
                (snapshot.SchemaVersion >= 4 && snapshot.LastNeedsAssessmentPeriod > lastPeriod))
                throw new InvalidOperationException("El periodo de evaluación de necesidades no coincide con el calendario guardado.");

            engine.BasicNeeds.RestoreState(
                snapshot.LastNeedsAssessmentPeriod,
                snapshot.LastNeedsReport,
                snapshot.BasicNeedsDefinitions);
        }

        if (snapshot.SchemaVersion >= 4)
        {
            if (snapshot.PublicServicesLastProcessedPeriod != snapshot.ConsumptionLastProcessedPeriod ||
                snapshot.PublicServicesLastProcessedPeriod > lastPeriod)
                throw new InvalidOperationException("Los periodos de servicios públicos y consumo no coinciden con el calendario guardado.");

            engine.PublicServices.RestoreState(
                snapshot.PublicServicesLastProcessedPeriod,
                snapshot.LastPublicServiceReport,
                snapshot.PublicServiceCapacities);
            engine.Consumption.RestoreState(
                snapshot.ConsumptionLastProcessedPeriod,
                snapshot.LastConsumptionReport,
                engine.BasicNeeds.Catalog);
            engine.History.RestoreState(snapshot.MonthlyHistory, lastPeriod);
            ValidatePublicServiceAndConsumptionConsistency(engine);
        }

        if (snapshot.SchemaVersion >= 5)
        {
            if (snapshot.LastDemographicAgingDay < 0 || snapshot.LastDemographicAgingDay > snapshot.CurrentDay ||
                snapshot.LastDemographicAgingDay % 360 != 0)
                throw new InvalidOperationException("El marcador de envejecimiento demográfico es inválido.");
            engine.Households.Restore(snapshot.Households, engine.Population);
            engine.Housing.Restore(snapshot.Housing, engine.Households);
            engine.Democracy.Restore(snapshot.Democracy);
            engine.Accountability.Restore(snapshot.Accountability);
            engine.CommunityWork.Restore(snapshot.CommunityWork, engine.Population);
            engine.Competition.Restore(snapshot.Competition);
            engine.Environment.Restore(snapshot.Environment);
            engine.FormalJustice.Restore(snapshot.FormalJustice);
            engine.RestorativeJustice.Restore(snapshot.RestorativeJustice);
            foreach (JusticeCase justiceCase in engine.RestorativeJustice.Cases.Where(c => c.Status is JusticeCaseStatus.Open or JusticeCaseStatus.RestorativeProcess))
                if (justiceCase.RequiredParties.Any(id => engine.Population.FindCitizen(id) is null))
                    throw new InvalidOperationException("Un proceso restaurativo vigente referencia a una persona inexistente.");
            engine.ScienceCouncil.Restore(snapshot.ScienceCouncil, id => engine.Population.FindCitizen(id) is not null);
            engine.Bioethics.Restore(snapshot.Bioethics, id => engine.Population.FindCitizen(id) is not null);
            engine.GenderEquality.Restore(snapshot.GenderEquality);
            engine.PublicSpacePermits.Restore(snapshot.PublicSpacePermits);
            engine.ConstitutionalCourt.Restore(snapshot.ConstitutionalCourt);
            engine.AI.Restore(snapshot.AIRegistry, id => engine.Population.FindCitizen(id) is not null);
            engine.AuditWorkflow.Restore(snapshot.AuditWorkflow, id => engine.Population.FindCitizen(id) is not null);
            foreach (Mandate mandate in engine.Democracy.Mandates.Where(m => m.IsActiveAt(engine.CurrentDay / 30)))
                if (engine.Population.FindCitizen(mandate.CitizenId) is null)
                    throw new InvalidOperationException("Un mandato vigente referencia a una persona inexistente.");
            foreach (PublicOfficial official in engine.Accountability.Officials.Where(o => o.Status is OfficialStatus.Active or OfficialStatus.SuspendedPendingInvestigation))
                if (engine.Population.FindCitizen(official.CitizenId) is null)
                    throw new InvalidOperationException("Un cargo público vigente referencia a una persona inexistente.");
        }

        foreach (Citizen citizen in engine.Population.Citizens)
        {
            if (citizen.EmployerOrganizationId.HasValue &&
                !engine.LaborMarket.Contracts.Any(c => c.IsActive &&
                    c.CitizenId == citizen.Id &&
                    c.OrganizationId == citizen.EmployerOrganizationId.Value))
                throw new InvalidOperationException("El guardado contiene un empleador sin contrato laboral activo.");
        }

        return engine;
    }

    private static void ValidatePublicServiceAndConsumptionConsistency(SimulationEngine engine)
    {
        MonthlyPublicServiceReport? services = engine.LastPublicServiceReport;
        MonthlyConsumptionReport? consumption = engine.LastConsumptionReport;
        if (services is null || consumption is null)
            return;

        if (services.PopulationCount != consumption.AssessedCitizens ||
            services.Period != consumption.Period)
            throw new InvalidOperationException("Los informes de servicios y consumo no describen la misma población y periodo.");

        IReadOnlyDictionary<PublicServiceType, decimal> cumulativeSpending =
            engine.PublicBudget.SpendingByService;
        foreach (PublicServiceDeliveryLine delivery in services.Deliveries)
        {
            decimal recordedSpending = cumulativeSpending.TryGetValue(delivery.Service, out decimal amount)
                ? amount : 0m;
            if (recordedSpending < delivery.TotalCost)
                throw new InvalidOperationException("El coste de un servicio entregado supera el gasto público registrado para esa categoría.");
        }

        foreach (CitizenConsumptionReport resident in consumption.Citizens)
        {
            foreach (NeedConsumptionLine need in resident.Needs)
            {
                PublicServiceType? service = NeedsConsumptionManager.ServiceFor(need.Type);
                decimal expectedPublicQuantity = service.HasValue && services.HasAccess(resident.CitizenId, service.Value)
                    ? 1m : 0m;
                if (need.PubliclyProvidedQuantity != expectedPublicQuantity)
                    throw new InvalidOperationException("La cobertura pública de una necesidad no coincide con el registro de residentes atendidos.");
            }
        }
    }

}
