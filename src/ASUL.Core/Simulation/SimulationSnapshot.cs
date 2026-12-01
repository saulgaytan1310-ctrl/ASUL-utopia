using ASUL.Core.Economy;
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

public sealed record SimulationSnapshot(
    int SchemaVersion,
    int Seed,
    int CurrentDay,
    decimal BasicIncomeAmount,
    decimal TreasuryBalance,
    IReadOnlyList<CitizenSnapshot> Citizens,
    IReadOnlyList<NeighborhoodSnapshot> Neighborhoods)
{
    public int LastProcessedEconomicPeriod { get; init; }
    public MonthlyEconomyReport? LastMonthlyReport { get; init; }
    public IReadOnlyList<OrganizationSnapshot> Organizations { get; init; } = [];
    public IReadOnlyList<EmploymentContractSnapshot> EmploymentContracts { get; init; } = [];
    public IReadOnlyList<MarketTransaction> MarketTransactions { get; init; } = [];
    public PublicBudgetSnapshot PublicBudget { get; init; } = new(0m, 0m, 0m, []);
    public int LastNeedsAssessmentPeriod { get; init; }
    public MonthlyNeedsReport? LastNeedsReport { get; init; }
    public IReadOnlyList<NeedBasketDefinition> BasicNeedsDefinitions { get; init; } = [];
    public IReadOnlyList<MarketOffer> MarketOffers { get; init; } = [];
    public IReadOnlyList<PublicServiceCapacity> PublicServiceCapacities { get; init; } = [];
    public int PublicServicesLastProcessedPeriod { get; init; }
    public MonthlyPublicServiceReport? LastPublicServiceReport { get; init; }
    public int ConsumptionLastProcessedPeriod { get; init; }
    public MonthlyConsumptionReport? LastConsumptionReport { get; init; }
    public IReadOnlyList<MonthlySimulationRecord> MonthlyHistory { get; init; } = [];
    public int LastDemographicAgingDay { get; init; }
    public HouseholdManagerSnapshot Households { get; init; } = new([]);
    public HousingManagerSnapshot Housing { get; init; } = new([], new Dictionary<Guid, Guid>());
    public DemocracyManagerSnapshot Democracy { get; init; } = new([], [], [], [], [], []);
    public PublicAccountabilitySnapshot Accountability { get; init; } = new([], [], [], [], [], [], 1);
    public CommunityServiceSnapshot CommunityWork { get; init; } = new([], []);
    public CompetitionManagerSnapshot Competition { get; init; } = new([], []);
    public EnvironmentalManagerSnapshot Environment { get; init; } = new([], [], [], [], []);
    public JusticeSystemSnapshot FormalJustice { get; init; } = new([], [], []);
    public JusticeManagerSnapshot RestorativeJustice { get; init; } = new([]);
    public ScienceCouncilSnapshot ScienceCouncil { get; init; } = new([], []);
    public BioethicsSnapshot Bioethics { get; init; } = new([]);
    public GenderEqualitySnapshot GenderEquality { get; init; } = new([], []);
    public PublicSpacePermitSnapshot PublicSpacePermits { get; init; } = new([], []);
    public ConstitutionalCourtSnapshot ConstitutionalCourt { get; init; } = new([], []);
    public AIRegistrySnapshot AIRegistry { get; init; } = new([]);
    public AuditWorkflowSnapshot AuditWorkflow { get; init; } = new([], [], []);
}

public sealed record CitizenSnapshot(
    Guid Id,
    string Name,
    int Age,
    string Occupation,
    decimal Money,
    decimal MonthlyIncome,
    double Health,
    double Happiness,
    decimal TaxDebt,
    int? LastIncomePeriod,
    int? LastTaxPeriod,
    Guid NeighborhoodId)
{
    public Guid? EmployerOrganizationId { get; init; }
    public decimal EmploymentIncomeThisPeriod { get; init; }
    public int? EmploymentIncomePeriod { get; init; }
    public bool IsStudent { get; init; }
    public bool HasCareResponsibilities { get; init; }
    public bool HasDisability { get; init; }
    public bool IsIll { get; init; }
}

public sealed record NeighborhoodSnapshot(Guid Id, string Name);

public sealed record OrganizationSnapshot(
    Guid Id,
    string Name,
    OrganizationType Type,
    decimal CashBalance,
    decimal CapitalContributed,
    decimal TotalRevenue,
    decimal TotalExpenses,
    decimal TotalWagesPaid,
    decimal TotalUnitsProduced,
    decimal TotalUnitsSold,
    IReadOnlyList<InventoryEntry> Inventory);

public sealed record EmploymentContractSnapshot(
    Guid Id,
    Guid CitizenId,
    Guid OrganizationId,
    decimal MonthlySalary,
    int WeeklyHours,
    int StartPeriod,
    int? EndPeriod,
    bool IsActive,
    decimal SalaryArrears,
    int? LastProcessedPeriod);

public sealed record PublicBudgetSnapshot(
    decimal AvailableBalance,
    decimal TotalReceived,
    decimal TotalSpent,
    IReadOnlyList<ServiceSpendingSnapshot> Spending);
