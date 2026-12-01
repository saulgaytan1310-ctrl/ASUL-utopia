using ASUL.Core.Economy;
using ASUL.Core.Population;
using ASUL.Core.Simulation;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class EconomyTests
{
    [Fact]
    public void BasicIncome_ShouldBeDistributed_WhenFundsAreSufficient()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Agricultura", 100m);
        population.AddCitizen(citizen);
        var economy = new EconomyManager(500m);
        economy.AddFunds(500m);
        bool result = economy.DistributeBasicIncome(population);
        Assert.True(result);
        Assert.Equal(600m, citizen.Money);
        Assert.Equal(0m, economy.TreasuryBalance);
    }

    [Fact]
    public void BasicIncome_ShouldNotBeDistributed_WhenFundsAreInsufficient()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Agricultura", 100m);
        population.AddCitizen(citizen);
        var economy = new EconomyManager(500m);
        economy.AddFunds(300m);
        bool result = economy.DistributeBasicIncome(population);
        Assert.False(result);
        Assert.Equal(100m, citizen.Money);
        Assert.Equal(300m, economy.TreasuryBalance);
    }

    [Fact]
    public void BasicIncome_ShouldPreserveTreasury_WhenDistributionFails()
    {
        var simulation = new SimulationEngine();
        simulation.Economy.AddFunds(1000m);
        decimal initialBalance = simulation.Economy.TreasuryBalance;
        bool result = simulation.DistributeBasicIncome();
        Assert.False(result);
        Assert.Equal(initialBalance, simulation.Economy.TreasuryBalance);
    }

    [Fact]
    public void CollectTaxes_ShouldAddCollectedTaxesToTreasury()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Agricultura", 2000m, 15000m);
        population.AddCitizen(citizen);
        var economy = new EconomyManager(500m);
        decimal collected = economy.CollectTaxes(population);
        Assert.Equal(750m, collected);
        Assert.Equal(750m, economy.TreasuryBalance);
        Assert.Equal(1250m, citizen.Money);
    }

    [Fact]
    public void Taxes_ShouldFinanceBasicIncomeDistribution()
    {
        var population = new PopulationManager();
        var citizen1 = new Citizen("Alex", 25, "Agricultura", 5000m, 15000m);
        var citizen2 = new Citizen("Maria", 30, "Educación", 5000m, 15000m);
        population.AddCitizen(citizen1);
        population.AddCitizen(citizen2);
        var economy = new EconomyManager(500m);
        decimal collected = economy.CollectTaxes(population);
        bool result = economy.DistributeBasicIncome(population);
        Assert.Equal(1500m, collected);
        Assert.True(result);
        Assert.Equal(4750m, citizen1.Money);
        Assert.Equal(4750m, citizen2.Money);
        Assert.Equal(500m, economy.TreasuryBalance);
    }

    [Fact]
    public void PayMonthlyIncome_ShouldCreditAllCitizens()
    {
        var population = new PopulationManager();
        var citizen1 = new Citizen("Alex", 25, "Agricultura", 1000m, 15000m);
        var citizen2 = new Citizen("Maria", 30, "Educación", 1000m, 8000m);
        population.AddCitizen(citizen1);
        population.AddCitizen(citizen2);
        var economy = new EconomyManager(500m);
        decimal totalPaid = economy.PayMonthlyIncome(population);
        Assert.Equal(23000m, totalPaid);
        Assert.Equal(16000m, citizen1.Money);
        Assert.Equal(9000m, citizen2.Money);
        Assert.Equal(0m, economy.TreasuryBalance);
    }

    [Fact]
    public void MonthlyCycle_ShouldNotDuplicateIncomeOrTaxWhenSamePeriodRepeats()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Educación", 0m, 15000m);
        population.AddCitizen(citizen);
        var economy = new EconomyManager(500m);
        var first = economy.ProcessMonthlyCycle(population, 1);
        decimal balanceAfterFirst = citizen.Money;
        decimal treasuryAfterFirst = economy.TreasuryBalance;
        var second = economy.ProcessMonthlyCycle(population, 1);
        Assert.Equal(15000m, first.GrossIncomePaid);
        Assert.Equal(750m, first.TaxesCollected);
        Assert.Equal(0m, second.GrossIncomePaid);
        Assert.Equal(0m, second.TaxesCollected);
        Assert.Equal(balanceAfterFirst, citizen.Money);
        Assert.Equal(treasuryAfterFirst, economy.TreasuryBalance);
    }

    [Fact]
    public void MonthlyCycle_ShouldCreateTaxDebtWhenCashCannotCoverTax()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Educación", 0m, 0m);
        population.AddCitizen(citizen);
        // A debt can be restored from a previous period; it is not possible to create tax from a zero-income citizen.
        citizen.RestoreState(100, 50, 100m, null, null);
        var economy = new EconomyManager(500m);
        var report = economy.ProcessMonthlyCycle(population, 1);
        Assert.Equal(0m, report.TaxesCollected);
        Assert.Equal(100m, citizen.TaxDebt);
        Assert.Equal(100m, report.TaxDebtOutstanding);
    }
    [Fact]
    public void BasicIncome_ShouldNotPartiallyDistributeWhenOneBalanceWouldOverflow()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Agricultura", decimal.MaxValue);
        population.AddCitizen(citizen);
        var economy = new EconomyManager(500m);
        economy.AddFunds(500m);

        bool result = economy.DistributeBasicIncome(population);

        Assert.False(result);
        Assert.Equal(decimal.MaxValue, citizen.Money);
        Assert.Equal(500m, economy.TreasuryBalance);
    }

}
