using ASUL.Core.Population;

namespace ASUL.Core.Economy;

public sealed class EconomyManager
{
    private readonly TaxSystem _taxSystem;

    public decimal TreasuryBalance { get; private set; }
    public decimal BasicIncomeAmount { get; }
    public int LastProcessedPeriod { get; private set; }

    public EconomyManager(decimal basicIncomeAmount)
    {
        if (basicIncomeAmount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(basicIncomeAmount));
        BasicIncomeAmount = basicIncomeAmount;
        _taxSystem = new TaxSystem();
    }

    public void AddFunds(decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        TreasuryBalance = checked(TreasuryBalance + amount);
    }

    public void RestoreTreasuryBalance(decimal amount, int lastProcessedPeriod = 0)
    {
        if (amount < 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (lastProcessedPeriod < 0)
            throw new ArgumentOutOfRangeException(nameof(lastProcessedPeriod));
        TreasuryBalance = amount;
        LastProcessedPeriod = lastProcessedPeriod;
    }

    /// <summary>Compatibility helper for isolated tests; the simulation uses a period-aware cycle.</summary>
    public decimal PayMonthlyIncome(PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(population);
        decimal totalPaid = 0m;
        foreach (Citizen citizen in population.Citizens)
        {
            citizen.ReceiveMoney(citizen.MonthlyIncome);
            totalPaid += citizen.MonthlyIncome;
        }
        return totalPaid;
    }

    /// <summary>Compatibility helper for isolated tests; the simulation uses a period-aware cycle.</summary>
    public decimal CollectTaxes(PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(population);
        decimal totalCollected = 0m;
        foreach (Citizen citizen in population.Citizens)
            totalCollected += _taxSystem.CollectTax(citizen);
        TreasuryBalance = checked(TreasuryBalance + totalCollected);
        return totalCollected;
    }

    public decimal CalculateDistributionCost(PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(population);
        return checked(BasicIncomeAmount * population.TotalPopulation);
    }

    public bool DistributeBasicIncome(PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(population);
        decimal totalCost = CalculateDistributionCost(population);
        if (TreasuryBalance < totalCost)
            return false;
        if (population.Citizens.Any(c => !c.CanReceiveMoney(BasicIncomeAmount)))
            return false;

        foreach (Citizen citizen in population.Citizens)
            citizen.ReceiveMoney(BasicIncomeAmount);

        TreasuryBalance -= totalCost;
        return true;
    }

    /// <summary>
    /// Runs one monthly cycle: payroll, other recurring income, progressive tax,
    /// then the basic income transfer. Repeating a period is a no-op.
    /// </summary>
    public MonthlyEconomyReport ProcessMonthlyCycle(
        PopulationManager population,
        int period,
        LaborMarket? laborMarket = null,
        OrganizationManager? organizations = null)
    {
        ArgumentNullException.ThrowIfNull(population);
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));
        if ((laborMarket is null) != (organizations is null))
            throw new ArgumentException("El mercado laboral y el registro de organizaciones deben proporcionarse juntos.");
        if (period < LastProcessedPeriod)
            throw new InvalidOperationException("No se puede procesar un ciclo económico anterior al último registrado.");

        decimal basicIncomeCost = CalculateDistributionCost(population);
        if (period == LastProcessedPeriod)
        {
            return new MonthlyEconomyReport(
                period, 0m, 0m, 0m, population.Citizens.Sum(c => c.TaxDebt),
                basicIncomeCost, false, TreasuryBalance)
            {
                OutstandingWageArrears = laborMarket?.Contracts.Sum(c => c.SalaryArrears) ?? 0m
            };
        }

        PayrollReport payroll = laborMarket is not null && organizations is not null
            ? laborMarket.PayMonthlyPayroll(population, organizations, period)
            : new PayrollReport(period, 0m, 0, 0m);

        decimal grossIncome = payroll.TotalPaid;
        decimal taxesDue = 0m;
        decimal taxesCollected = 0m;

        foreach (Citizen citizen in population.Citizens)
        {
            decimal creditedRecurringIncome = citizen.CreditMonthlyIncome(period);
            grossIncome = checked(grossIncome + creditedRecurringIncome);

            decimal taxableIncome = citizen.TaxableIncomeForPeriod(period);
            taxesDue = checked(taxesDue + _taxSystem.CalculateTax(taxableIncome));
            taxesCollected = checked(taxesCollected + _taxSystem.CollectTax(citizen, period));
        }

        TreasuryBalance = checked(TreasuryBalance + taxesCollected);
        decimal debtOutstanding = population.Citizens.Sum(c => c.TaxDebt);
        bool distributed = DistributeBasicIncome(population);
        LastProcessedPeriod = period;

        return new MonthlyEconomyReport(
            period,
            grossIncome,
            taxesDue,
            taxesCollected,
            debtOutstanding,
            basicIncomeCost,
            distributed,
            TreasuryBalance)
        {
            PayrollPaid = payroll.TotalPaid,
            OutstandingWageArrears = payroll.OutstandingWageArrears
        };
    }

    /// <summary>Moves treasury funds to the public-services budget without creating money.</summary>
    public bool TransferToPublicBudget(PublicBudgetManager publicBudget, decimal amount)
    {
        ArgumentNullException.ThrowIfNull(publicBudget);
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (TreasuryBalance < amount)
            return false;

        publicBudget.ReceiveFunds(amount);
        TreasuryBalance -= amount;
        return true;
    }
}
