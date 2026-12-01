namespace ASUL.Core.Economy;

public sealed record MonthlyEconomyReport(
    int Period,
    decimal GrossIncomePaid,
    decimal TaxesDue,
    decimal TaxesCollected,
    decimal TaxDebtOutstanding,
    decimal BasicIncomeCost,
    bool BasicIncomeDistributed,
    decimal TreasuryAfter)
{
    public decimal PayrollPaid { get; init; }
    public decimal OutstandingWageArrears { get; init; }
}
