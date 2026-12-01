namespace ASUL.Core.Population;

/// <summary>Represents one resident. Money is the resident's available cash balance.</summary>
public sealed class Citizen
{
    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public int Age { get; private set; }
    public bool IsStudent { get; private set; }
    public bool HasCareResponsibilities { get; private set; }
    public bool HasDisability { get; private set; }
    public bool IsIll { get; private set; }
    public string Occupation { get; private set; }
    public decimal Money { get; private set; }
    public decimal MonthlyIncome { get; private set; }
    public double Health { get; private set; }
    public double Happiness { get; private set; }
    public decimal TaxDebt { get; private set; }
    public int? LastIncomePeriod { get; private set; }
    public int? LastTaxPeriod { get; private set; }
    public Guid? EmployerOrganizationId { get; private set; }
    public decimal EmploymentIncomeThisPeriod { get; private set; }
    public int? EmploymentIncomePeriod { get; private set; }
    public decimal TaxableIncomeForPeriod(int period) =>
        MonthlyIncome + (EmploymentIncomePeriod == period ? EmploymentIncomeThisPeriod : 0m);

    public Citizen(
        string name,
        int age,
        string occupation,
        decimal initialMoney,
        decimal monthlyIncome = 0m,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("El nombre es obligatorio.", nameof(name));
        if (age is < 0 or > 120)
            throw new ArgumentOutOfRangeException(nameof(age));
        if (string.IsNullOrWhiteSpace(occupation))
            throw new ArgumentException("La ocupación es obligatoria.", nameof(occupation));
        if (initialMoney < 0m)
            throw new ArgumentOutOfRangeException(nameof(initialMoney));
        if (monthlyIncome < 0m)
            throw new ArgumentOutOfRangeException(nameof(monthlyIncome));

        Id = id ?? Guid.NewGuid();
        if (Id == Guid.Empty)
            throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));

        Name = name.Trim();
        Age = age;
        Occupation = occupation.Trim();
        Money = initialMoney;
        MonthlyIncome = monthlyIncome;
        Health = 100d;
        Happiness = 50d;
    }

    public bool CanReceiveMoney(decimal amount) =>
        amount >= 0m && Money <= decimal.MaxValue - amount;

    public void ReceiveMoney(decimal amount)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (!CanReceiveMoney(amount))
            throw new OverflowException("El saldo del ciudadano superaría el límite decimal.");
        Money += amount;
    }

    public bool SpendMoney(decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (Money < amount)
            return false;
        Money -= amount;
        return true;
    }

    /// <summary>Credits gross income once for each monotonically increasing period number.</summary>
    public decimal CreditMonthlyIncome(int period)
    {
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period), "El periodo debe comenzar en 1.");
        if (LastIncomePeriod == period)
            return 0m;
        if (LastIncomePeriod.HasValue && period < LastIncomePeriod.Value)
            throw new InvalidOperationException("No se puede retroceder el periodo de ingresos.");

        ReceiveMoney(MonthlyIncome);
        LastIncomePeriod = period;
        return MonthlyIncome;
    }

    /// <summary>Collects current tax plus any outstanding tax debt, at most up to available cash.</summary>
    public decimal PayTax(decimal currentTaxDue, int period)
    {
        if (currentTaxDue < 0m)
            throw new ArgumentOutOfRangeException(nameof(currentTaxDue));
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (LastTaxPeriod == period)
            return 0m;
        if (LastTaxPeriod.HasValue && period < LastTaxPeriod.Value)
            throw new InvalidOperationException("No se puede retroceder el periodo fiscal.");

        decimal totalDue = currentTaxDue + TaxDebt;
        decimal paid = Math.Min(Money, totalDue);
        Money -= paid;
        TaxDebt = totalDue - paid;
        LastTaxPeriod = period;
        return paid;
    }

    public void AssignEmployer(Guid organizationId)
    {
        if (organizationId == Guid.Empty)
            throw new ArgumentException("El identificador de la organización es obligatorio.", nameof(organizationId));
        if (EmployerOrganizationId.HasValue)
            throw new InvalidOperationException("El ciudadano ya tiene una organización empleadora.");
        EmployerOrganizationId = organizationId;
    }

    public void ClearEmployer(Guid organizationId)
    {
        if (EmployerOrganizationId == organizationId)
            EmployerOrganizationId = null;
    }

    public void RecordEmploymentIncome(decimal amount, int period)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if (EmploymentIncomePeriod.HasValue && EmploymentIncomePeriod.Value > period)
            throw new InvalidOperationException("No se puede retroceder el periodo de ingresos laborales.");
        decimal currentPeriodIncome = EmploymentIncomePeriod == period ? EmploymentIncomeThisPeriod : 0m;
        decimal updatedPeriodIncome = checked(currentPeriodIncome + amount);
        if (!CanReceiveMoney(amount))
            throw new OverflowException("El saldo del ciudadano superaría el límite decimal.");

        ReceiveMoney(amount);
        EmploymentIncomePeriod = period;
        EmploymentIncomeThisPeriod = updatedPeriodIncome;
    }

    /// <summary>Advances age by one simulated year; existing ages are never recomputed on save migration.</summary>
    public void AdvanceOneYear()
    {
        if (Age < 120) Age++;
    }

    public void SetCivicProfile(bool isStudent, bool hasCareResponsibilities, bool hasDisability, bool isIll)
    {
        IsStudent = isStudent;
        HasCareResponsibilities = hasCareResponsibilities;
        HasDisability = hasDisability;
        IsIll = isIll;
    }

    public void ChangeCondition(double healthDelta, double happinessDelta)
    {
        if (!double.IsFinite(healthDelta))
            throw new ArgumentOutOfRangeException(nameof(healthDelta));
        if (!double.IsFinite(happinessDelta))
            throw new ArgumentOutOfRangeException(nameof(happinessDelta));
        Health = Math.Clamp(Health + healthDelta, 0d, 100d);
        Happiness = Math.Clamp(Happiness + happinessDelta, 0d, 100d);
    }

    public void RestoreState(
        double health,
        double happiness,
        decimal taxDebt,
        int? lastIncomePeriod,
        int? lastTaxPeriod,
        Guid? employerOrganizationId = null,
        decimal employmentIncomeThisPeriod = 0m,
        int? employmentIncomePeriod = null,
        bool isStudent = false,
        bool hasCareResponsibilities = false,
        bool hasDisability = false,
        bool isIll = false)
    {
        if (health is < 0d or > 100d || double.IsNaN(health))
            throw new ArgumentOutOfRangeException(nameof(health));
        if (happiness is < 0d or > 100d || double.IsNaN(happiness))
            throw new ArgumentOutOfRangeException(nameof(happiness));
        if (taxDebt < 0m)
            throw new ArgumentOutOfRangeException(nameof(taxDebt));
        if (lastIncomePeriod.HasValue && lastIncomePeriod.Value < 1)
            throw new ArgumentOutOfRangeException(nameof(lastIncomePeriod));
        if (lastTaxPeriod.HasValue && lastTaxPeriod.Value < 1)
            throw new ArgumentOutOfRangeException(nameof(lastTaxPeriod));
        if (employerOrganizationId == Guid.Empty)
            throw new ArgumentException("El identificador del empleador no puede estar vacío.", nameof(employerOrganizationId));
        if (employmentIncomeThisPeriod < 0m)
            throw new ArgumentOutOfRangeException(nameof(employmentIncomeThisPeriod));
        if (employmentIncomePeriod.HasValue && employmentIncomePeriod.Value < 1)
            throw new ArgumentOutOfRangeException(nameof(employmentIncomePeriod));
        if (employmentIncomeThisPeriod > 0m && !employmentIncomePeriod.HasValue)
            throw new ArgumentException("Los ingresos laborales requieren un periodo.", nameof(employmentIncomePeriod));

        Health = health;
        Happiness = happiness;
        TaxDebt = taxDebt;
        LastIncomePeriod = lastIncomePeriod;
        LastTaxPeriod = lastTaxPeriod;
        EmployerOrganizationId = employerOrganizationId;
        EmploymentIncomeThisPeriod = employmentIncomeThisPeriod;
        EmploymentIncomePeriod = employmentIncomePeriod;
        IsStudent = isStudent;
        HasCareResponsibilities = hasCareResponsibilities;
        HasDisability = hasDisability;
        IsIll = isIll;
    }
}
