using ASUL.Core.Population;

namespace ASUL.Core.Economy;

/// <summary>Prototype progressive income-tax schedule. Brackets are marginal, not flat.</summary>
public sealed class TaxSystem
{
    public decimal CalculateTax(decimal monthlyIncome)
    {
        if (monthlyIncome < 0m)
            throw new ArgumentOutOfRangeException(nameof(monthlyIncome));

        decimal tax = 0m;
        if (monthlyIncome <= 5_000m)
            return 0m;

        tax += Math.Min(monthlyIncome - 5_000m, 5_000m) * 0.05m;
        if (monthlyIncome <= 10_000m)
            return tax;

        tax += Math.Min(monthlyIncome - 10_000m, 10_000m) * 0.10m;
        if (monthlyIncome <= 20_000m)
            return tax;

        tax += (monthlyIncome - 20_000m) * 0.15m;
        return decimal.Round(tax, 2, MidpointRounding.ToEven);
    }

    /// <summary>Compatibility helper: attempts to collect this period's tax from current cash.</summary>
    public decimal CollectTax(Citizen citizen)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        decimal tax = CalculateTax(citizen.MonthlyIncome);
        if (tax == 0m || !citizen.SpendMoney(tax))
            return 0m;
        return tax;
    }

    /// <summary>Period-aware collection; records unpaid amounts as tax debt and prevents duplicate collection.</summary>
    public decimal CollectTax(Citizen citizen, int period)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        return citizen.PayTax(CalculateTax(citizen.TaxableIncomeForPeriod(period)), period);
    }
}
