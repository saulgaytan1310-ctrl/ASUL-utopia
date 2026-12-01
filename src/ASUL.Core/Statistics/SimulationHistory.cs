namespace ASUL.Core.Statistics;

/// <summary>
/// Stores one compact, aggregate record per simulated month. It deliberately
/// excludes names and individual financial data so long-running histories remain small.
/// </summary>
public sealed class SimulationHistory
{
    private readonly List<MonthlySimulationRecord> _records = [];

    public IReadOnlyList<MonthlySimulationRecord> Records => _records.AsReadOnly();

    /// <summary>Adds one monthly record. Repeating an identical period is idempotent.</summary>
    public void Add(MonthlySimulationRecord record)
    {
        ArgumentNullException.ThrowIfNull(record);
        ValidateRecord(record);

        MonthlySimulationRecord? last = _records.LastOrDefault();
        if (last is not null)
        {
            if (record.Period == last.Period && record == last)
                return;
            if (record.Period <= last.Period)
                throw new InvalidOperationException("El historial no admite periodos repetidos o retrocesos.");
            if (record.Period != last.Period + 1)
                throw new InvalidOperationException("Los periodos del historial deben ser consecutivos.");
        }

        _records.Add(record);
    }

    internal void RestoreState(
        IEnumerable<MonthlySimulationRecord> records,
        int lastEconomicPeriod)
    {
        ArgumentNullException.ThrowIfNull(records);
        if (lastEconomicPeriod < 0)
            throw new ArgumentOutOfRangeException(nameof(lastEconomicPeriod));

        MonthlySimulationRecord[] restored = records.ToArray();
        for (int index = 0; index < restored.Length; index++)
        {
            MonthlySimulationRecord record = restored[index]
                ?? throw new InvalidOperationException("El historial contiene un registro nulo.");
            ValidateRecord(record);

            if (index > 0 && record.Period != restored[index - 1].Period + 1)
                throw new InvalidOperationException("El historial contiene periodos duplicados o discontinuos.");
        }

        if (restored.Length > 0 && restored[^1].Period != lastEconomicPeriod)
            throw new InvalidOperationException("El último registro histórico no coincide con el último ciclo económico.");

        _records.Clear();
        _records.AddRange(restored);
    }

    private static void ValidateRecord(MonthlySimulationRecord record)
    {
        if (record.Period < 1 || record.Day < 30 || record.Day % 30 != 0 || record.Day / 30 != record.Period ||
            record.Population < 0 || record.ActiveEmployment < 0 || record.ActiveEmployment > record.Population ||
            record.UnemployedWorkingAge < 0 || record.UnemployedWorkingAge > record.Population ||
            !double.IsFinite(record.AverageHealth) || record.AverageHealth is < 0d or > 100d ||
            !double.IsFinite(record.AverageHappiness) || record.AverageHappiness is < 0d or > 100d ||
            record.AverageBasketAffordability is < 0m or > 1m ||
            record.AverageNeedFulfillment is < 0m or > 1m ||
            record.FullySatisfiedCitizens < 0 || record.CitizensWithUnmetNeeds < 0 ||
            record.FullySatisfiedCitizens + record.CitizensWithUnmetNeeds != record.Population ||
            record.TotalUnmetNeedUnits < 0m || record.PublicServiceSlotsDelivered < 0 ||
            record.PublicServiceCost < 0m || record.MarketConsumptionSpending < 0m ||
            record.MarketSales < 0m || record.TaxesCollected < 0m || record.PayrollPaid < 0m ||
            record.OutstandingWageArrears < 0m || record.TreasuryBalance < 0m ||
            record.PublicBudgetBalance < 0m || record.OrganizationCount < 0 ||
            record.TotalOrganizationCash < 0m || record.TotalInventoryUnits < 0m)
        {
            throw new InvalidOperationException("Un registro mensual contiene métricas inválidas o contradictorias.");
        }
    }
}

public sealed record MonthlySimulationRecord(
    int Period,
    int Day,
    int Population,
    int ActiveEmployment,
    int UnemployedWorkingAge,
    double AverageHealth,
    double AverageHappiness,
    decimal AverageBasketAffordability,
    decimal AverageNeedFulfillment,
    int FullySatisfiedCitizens,
    int CitizensWithUnmetNeeds,
    decimal TotalUnmetNeedUnits,
    int PublicServiceSlotsDelivered,
    decimal PublicServiceCost,
    decimal MarketConsumptionSpending,
    decimal MarketSales,
    decimal TaxesCollected,
    decimal PayrollPaid,
    decimal OutstandingWageArrears,
    bool BasicIncomeDistributed,
    decimal TreasuryBalance,
    decimal PublicBudgetBalance,
    int OrganizationCount,
    decimal TotalOrganizationCash,
    decimal TotalInventoryUnits);
