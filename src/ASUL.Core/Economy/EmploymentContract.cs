using ASUL.Core.Population;

namespace ASUL.Core.Economy;

/// <summary>A monthly employment agreement. Unpaid wages remain as arrears.</summary>
public sealed class EmploymentContract
{
    public Guid Id { get; private set; }
    public Guid CitizenId { get; private set; }
    public Guid OrganizationId { get; private set; }
    public decimal MonthlySalary { get; private set; }
    public int WeeklyHours { get; private set; }
    public int StartPeriod { get; private set; }
    public int? EndPeriod { get; private set; }
    public bool IsActive { get; private set; }
    public decimal SalaryArrears { get; private set; }
    public int? LastProcessedPeriod { get; private set; }

    public EmploymentContract(
        Guid citizenId,
        Guid organizationId,
        decimal monthlySalary,
        int weeklyHours,
        int startPeriod,
        Guid? id = null)
    {
        if (citizenId == Guid.Empty)
            throw new ArgumentException("El identificador del ciudadano es obligatorio.", nameof(citizenId));
        if (organizationId == Guid.Empty)
            throw new ArgumentException("El identificador de la organización es obligatorio.", nameof(organizationId));
        if (monthlySalary <= 0m)
            throw new ArgumentOutOfRangeException(nameof(monthlySalary));
        if (weeklyHours is < 1 or > 60)
            throw new ArgumentOutOfRangeException(nameof(weeklyHours), "La jornada semanal debe estar entre 1 y 60 horas.");
        if (startPeriod < 1)
            throw new ArgumentOutOfRangeException(nameof(startPeriod));

        Id = id ?? Guid.NewGuid();
        if (Id == Guid.Empty)
            throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));

        CitizenId = citizenId;
        OrganizationId = organizationId;
        MonthlySalary = monthlySalary;
        WeeklyHours = weeklyHours;
        StartPeriod = startPeriod;
        IsActive = true;
    }

    public void Terminate(int period)
    {
        if (period < StartPeriod)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (LastProcessedPeriod.HasValue && period < LastProcessedPeriod.Value)
            throw new InvalidOperationException("No se puede terminar un contrato en un periodo anterior al último pago.");
        IsActive = false;
        EndPeriod = period;
    }

    internal decimal ProcessPayroll(Citizen citizen, EconomicOrganization organization, int period)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        ArgumentNullException.ThrowIfNull(organization);
        if (citizen.Id != CitizenId || organization.Id != OrganizationId)
            throw new InvalidOperationException("El contrato no coincide con el ciudadano y la organización proporcionados.");
        if (period < StartPeriod)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (LastProcessedPeriod == period)
            return 0m;
        if (LastProcessedPeriod.HasValue && period < LastProcessedPeriod.Value)
            throw new InvalidOperationException("No se puede retroceder el periodo de nómina.");

        bool employedDuringPeriod = period >= StartPeriod &&
            (!EndPeriod.HasValue || period <= EndPeriod.Value);
        decimal currentSalaryDue = employedDuringPeriod ? MonthlySalary : 0m;
        decimal totalDue = checked(SalaryArrears + currentSalaryDue);
        decimal paid = Math.Min(organization.CashBalance, totalDue);

        if (paid > 0m)
        {
            if (citizen.EmploymentIncomePeriod.HasValue && citizen.EmploymentIncomePeriod.Value > period)
                throw new InvalidOperationException("No se puede registrar nómina en un periodo anterior al del ciudadano.");
            if (!citizen.CanReceiveMoney(paid))
                throw new OverflowException("El saldo del ciudadano no puede recibir la nómina.");
            if (!organization.PayWages(paid))
                throw new InvalidOperationException("No se pudo completar un pago de nómina previamente validado.");
            citizen.RecordEmploymentIncome(paid, period);
        }

        SalaryArrears = totalDue - paid;
        LastProcessedPeriod = period;
        return paid;
    }

    internal void RestoreState(bool isActive, decimal salaryArrears, int? lastProcessedPeriod, int? endPeriod)
    {
        if (salaryArrears < 0m)
            throw new ArgumentOutOfRangeException(nameof(salaryArrears));
        if (lastProcessedPeriod.HasValue && lastProcessedPeriod.Value < StartPeriod)
            throw new ArgumentOutOfRangeException(nameof(lastProcessedPeriod));
        if (endPeriod.HasValue && endPeriod.Value < StartPeriod)
            throw new ArgumentOutOfRangeException(nameof(endPeriod));
        if (isActive && endPeriod.HasValue)
            throw new InvalidOperationException("Un contrato activo no puede tener periodo de terminación.");

        IsActive = isActive;
        SalaryArrears = salaryArrears;
        LastProcessedPeriod = lastProcessedPeriod;
        EndPeriod = endPeriod;
    }
}
