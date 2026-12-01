using ASUL.Core.Simulation;
using ASUL.Core.Statistics;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class SimulationHistoryTests
{
    [Fact]
    public void Simulation_ShouldRecordAggregateMetricsAtEachMonthlyBoundary()
    {
        var simulation = new SimulationEngine(seed: 301, initialPopulation: 6);
        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        MonthlySimulationRecord record = Assert.Single(simulation.History.Records);

        Assert.Equal(1, record.Period);
        Assert.Equal(30, record.Day);
        Assert.Equal(6, record.Population);
        Assert.Equal(simulation.Population.AverageHealth, record.AverageHealth);
        Assert.Equal(simulation.Population.AverageHappiness, record.AverageHappiness);
        Assert.Equal(simulation.LastConsumptionReport!.AverageFulfillmentRatio, record.AverageNeedFulfillment);
        Assert.Equal(simulation.LastPublicServiceReport!.TotalServiceSlotsDelivered, record.PublicServiceSlotsDelivered);
        Assert.Equal(simulation.Economy.TreasuryBalance, record.TreasuryBalance);
    }

    [Fact]
    public void Simulation_ShouldPreserveConsecutiveMonthlyHistory()
    {
        var simulation = new SimulationEngine(seed: 302, initialPopulation: 4);
        simulation.Start();
        for (int day = 0; day < 60; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        Assert.Equal(2, simulation.History.Records.Count);
        Assert.Equal(new[] { 1, 2 }, simulation.History.Records.Select(item => item.Period));
        Assert.Equal(new[] { 30, 60 }, simulation.History.Records.Select(item => item.Day));
    }

    [Fact]
    public void History_ShouldTreatAnIdenticalLatestRecordAsIdempotent()
    {
        var simulation = new SimulationEngine(seed: 303, initialPopulation: 1);
        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        MonthlySimulationRecord record = Assert.Single(simulation.History.Records);
        simulation.History.Add(record);

        Assert.Single(simulation.History.Records);
    }

    [Fact]
    public void History_ShouldRejectPeriodsWithGapsOrGoingBackwards()
    {
        var history = new SimulationHistory();
        MonthlySimulationRecord first = CreateRecord(1);
        history.Add(first);

        Assert.Throws<InvalidOperationException>(() => history.Add(CreateRecord(3)));
        Assert.Throws<InvalidOperationException>(() => history.Add(CreateRecord(1) with { TreasuryBalance = 1m }));
    }

    [Fact]
    public void History_ShouldRejectImpossibleAggregateValues()
    {
        var history = new SimulationHistory();
        MonthlySimulationRecord invalid = CreateRecord(1) with
        {
            AverageNeedFulfillment = 1.2m
        };

        Assert.Throws<InvalidOperationException>(() => history.Add(invalid));
    }

    [Fact]
    public void Snapshot_ShouldPersistAndRestoreMonthlyHistory()
    {
        var original = new SimulationEngine(seed: 304, initialPopulation: 5);
        original.Start();
        for (int day = 0; day < 60; day++)
            original.AdvanceDay();
        original.Pause();

        SimulationEngine restored = SimulationEngine.FromSnapshot(original.CreateSnapshot());

        Assert.Equal(2, restored.History.Records.Count);
        Assert.Equal(original.History.Records, restored.History.Records);
        Assert.Equal(2, restored.History.Records[^1].Period);
    }

    [Fact]
    public void Snapshot_ShouldRejectHistoryThatDoesNotReachLatestEconomicPeriod()
    {
        var original = new SimulationEngine(seed: 305, initialPopulation: 2);
        original.Start();
        for (int day = 0; day < 60; day++)
            original.AdvanceDay();
        original.Pause();

        SimulationSnapshot tampered = original.CreateSnapshot() with
        {
            MonthlyHistory = original.History.Records.Take(1).ToArray()
        };

        Assert.Throws<InvalidOperationException>(() => SimulationEngine.FromSnapshot(tampered));
    }

    private static MonthlySimulationRecord CreateRecord(int period) => new(
        period,
        period * 30,
        2,
        1,
        1,
        90d,
        70d,
        0.8m,
        0.7m,
        1,
        1,
        2m,
        1,
        100m,
        200m,
        200m,
        50m,
        300m,
        0m,
        true,
        1000m,
        200m,
        1,
        500m,
        3m);
}
