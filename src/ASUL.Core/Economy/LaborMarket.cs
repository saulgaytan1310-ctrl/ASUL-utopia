using ASUL.Core.Population;

namespace ASUL.Core.Economy;

/// <summary>Registers job relationships and runs wage payments against organization cash.</summary>
public sealed class LaborMarket
{
    private readonly List<EmploymentContract> _contracts = [];

    public IReadOnlyList<EmploymentContract> Contracts => _contracts.AsReadOnly();
    public int ActiveEmploymentCount => _contracts.Count(c => c.IsActive);
    public int UnemployedWorkingAgeCount(PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(population);
        return population.Citizens.Count(c => c.Age >= 18 && !c.EmployerOrganizationId.HasValue);
    }

    public EmploymentContract Hire(
        PopulationManager population,
        OrganizationManager organizations,
        Guid citizenId,
        Guid organizationId,
        decimal monthlySalary,
        int weeklyHours = 40,
        int startPeriod = 1)
    {
        ArgumentNullException.ThrowIfNull(population);
        ArgumentNullException.ThrowIfNull(organizations);
        Citizen citizen = population.FindCitizen(citizenId)
            ?? throw new KeyNotFoundException("No se encontró al ciudadano para contratar.");
        EconomicOrganization organization = organizations.FindById(organizationId)
            ?? throw new KeyNotFoundException("No se encontró la organización empleadora.");
        return Hire(citizen, organization, monthlySalary, weeklyHours, startPeriod);
    }

    public EmploymentContract Hire(
        Citizen citizen,
        EconomicOrganization organization,
        decimal monthlySalary,
        int weeklyHours = 40,
        int startPeriod = 1)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        ArgumentNullException.ThrowIfNull(organization);
        if (citizen.Age < 18)
            throw new InvalidOperationException("En este modelo inicial, solo personas adultas pueden celebrar contratos laborales.");
        if (citizen.EmployerOrganizationId.HasValue || _contracts.Any(c => c.CitizenId == citizen.Id && c.IsActive))
            throw new InvalidOperationException("El ciudadano ya tiene un contrato laboral activo.");

        var contract = new EmploymentContract(
            citizen.Id, organization.Id, monthlySalary, weeklyHours, startPeriod);
        citizen.AssignEmployer(organization.Id);
        _contracts.Add(contract);
        return contract;
    }

    public bool Dismiss(Citizen citizen, int period)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        EmploymentContract? contract = _contracts.LastOrDefault(c => c.CitizenId == citizen.Id && c.IsActive);
        if (contract is null)
            return false;

        contract.Terminate(period);
        citizen.ClearEmployer(contract.OrganizationId);
        return true;
    }

    public PayrollReport PayMonthlyPayroll(
        PopulationManager population,
        OrganizationManager organizations,
        int period)
    {
        ArgumentNullException.ThrowIfNull(population);
        ArgumentNullException.ThrowIfNull(organizations);
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));

        decimal totalPaid = 0m;
        int contractsPaid = 0;

        foreach (EmploymentContract contract in _contracts)
        {
            bool employedDuringPeriod = period >= contract.StartPeriod &&
                (!contract.EndPeriod.HasValue || period <= contract.EndPeriod.Value);
            if (!employedDuringPeriod && contract.SalaryArrears == 0m)
                continue;

            Citizen? citizen = population.FindCitizen(contract.CitizenId);
            EconomicOrganization? organization = organizations.FindById(contract.OrganizationId);
            if (citizen is null)
                throw new InvalidOperationException("No se puede pagar una nómina: el trabajador no está en la población.");
            if (organization is null)
                throw new InvalidOperationException("No se puede pagar una nómina: la organización no está registrada.");

            decimal paid = contract.ProcessPayroll(citizen, organization, period);
            if (paid > 0m)
            {
                totalPaid += paid;
                contractsPaid++;
            }
        }

        decimal outstanding = _contracts.Sum(c => c.SalaryArrears);
        return new PayrollReport(period, totalPaid, contractsPaid, outstanding);
    }

    internal void RestoreContract(EmploymentContract contract, PopulationManager population, OrganizationManager organizations)
    {
        ArgumentNullException.ThrowIfNull(contract);
        ArgumentNullException.ThrowIfNull(population);
        ArgumentNullException.ThrowIfNull(organizations);
        if (_contracts.Any(c => c.Id == contract.Id))
            throw new InvalidOperationException("El contrato ya está registrado.");
        Citizen? citizen = population.FindCitizen(contract.CitizenId);
        if (organizations.FindById(contract.OrganizationId) is null)
            throw new InvalidOperationException("El contrato guardado apunta a una organización inexistente.");
        bool hasUnprocessedFinalSalary = contract.EndPeriod.HasValue &&
            (!contract.LastProcessedPeriod.HasValue ||
             contract.LastProcessedPeriod.Value < contract.EndPeriod.Value);
        if ((contract.IsActive || contract.SalaryArrears > 0m || hasUnprocessedFinalSalary) && citizen is null)
            throw new InvalidOperationException("Un contrato activo, con salario final pendiente o con atrasos requiere que el ciudadano siga registrado.");
        if (contract.IsActive && _contracts.Any(c => c.CitizenId == contract.CitizenId && c.IsActive))
            throw new InvalidOperationException("Un ciudadano no puede tener dos contratos activos.");

        _contracts.Add(contract);
        if (contract.IsActive)
        {
            Citizen activeCitizen = citizen!;
            if (!activeCitizen.EmployerOrganizationId.HasValue)
                activeCitizen.AssignEmployer(contract.OrganizationId);
            else if (activeCitizen.EmployerOrganizationId.Value != contract.OrganizationId)
                throw new InvalidOperationException("El empleador del ciudadano no coincide con el contrato guardado.");
        }
    }

    internal void EnsureCitizenCanLeave(Guid citizenId)
    {
        if (_contracts.Any(c => c.CitizenId == citizenId && c.IsActive))
            throw new InvalidOperationException("Antes de retirar al ciudadano, debe terminarse su contrato laboral.");
        if (_contracts.Any(c => c.CitizenId == citizenId && c.SalaryArrears > 0m))
            throw new InvalidOperationException("No se puede retirar al ciudadano mientras existan salarios pendientes de pago.");
        if (_contracts.Any(c => c.CitizenId == citizenId && c.EndPeriod.HasValue &&
            (!c.LastProcessedPeriod.HasValue || c.LastProcessedPeriod.Value < c.EndPeriod.Value)))
            throw new InvalidOperationException("No se puede retirar al ciudadano antes de procesar el salario del último periodo contratado.");
        // Closed and settled contracts remain in the ledger for historical accountability.
    }
}

public sealed record PayrollReport(
    int Period,
    decimal TotalPaid,
    int ContractsPaid,
    decimal OutstandingWageArrears);
