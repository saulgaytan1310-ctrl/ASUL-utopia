using ASUL.Core.Economy;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class MonthlyEconomyIntegrationTests
{
    [Fact]
    public void MonthlyCycle_ShouldConnectPayrollTaxesAndBasicIncome()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m, 0m);
        population.AddCitizen(citizen);

        var organization = new EconomicOrganization("Cooperativa Agrícola", OrganizationType.WorkerCooperative, 20000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var laborMarket = new LaborMarket();
        laborMarket.Hire(citizen, organization, 15000m);
        var economy = new EconomyManager(500m);

        MonthlyEconomyReport report = economy.ProcessMonthlyCycle(population, 1, laborMarket, organizations);

        Assert.Equal(15000m, report.PayrollPaid);
        Assert.Equal(15000m, report.GrossIncomePaid);
        Assert.Equal(750m, report.TaxesDue);
        Assert.Equal(750m, report.TaxesCollected);
        Assert.True(report.BasicIncomeDistributed);
        Assert.Equal(14750m, citizen.Money);
        Assert.Equal(5000m, organization.CashBalance);
        Assert.Equal(250m, economy.TreasuryBalance);
    }

    [Fact]
    public void MonthlyCycle_ShouldNotDuplicatePayrollTaxesOrBasicIncomeWhenRepeated()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Educación", 0m, 0m);
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 20000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var laborMarket = new LaborMarket();
        laborMarket.Hire(citizen, organization, 15000m);
        var economy = new EconomyManager(500m);

        economy.ProcessMonthlyCycle(population, 1, laborMarket, organizations);
        decimal citizenBalance = citizen.Money;
        decimal organizationBalance = organization.CashBalance;
        decimal treasuryBalance = economy.TreasuryBalance;
        MonthlyEconomyReport repeated = economy.ProcessMonthlyCycle(population, 1, laborMarket, organizations);

        Assert.Equal(0m, repeated.PayrollPaid);
        Assert.Equal(0m, repeated.TaxesCollected);
        Assert.False(repeated.BasicIncomeDistributed);
        Assert.Equal(citizenBalance, citizen.Money);
        Assert.Equal(organizationBalance, organization.CashBalance);
        Assert.Equal(treasuryBalance, economy.TreasuryBalance);
    }

    [Fact]
    public void MonthlyCycle_ShouldAccumulateUnpaidWagesWhenOrganizationIsUnderfunded()
    {
        var population = new PopulationManager();
        var citizen = new Citizen("Alex", 25, "Educación", 0m, 0m);
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 3000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var laborMarket = new LaborMarket();
        var contract = laborMarket.Hire(citizen, organization, 5000m);
        var economy = new EconomyManager(500m);

        MonthlyEconomyReport report = economy.ProcessMonthlyCycle(population, 1, laborMarket, organizations);

        Assert.Equal(3000m, report.PayrollPaid);
        Assert.Equal(2000m, report.OutstandingWageArrears);
        Assert.Equal(2000m, contract.SalaryArrears);
        Assert.Equal(3000m, citizen.Money);
        Assert.False(report.BasicIncomeDistributed);
    }

    [Fact]
    public void MonthlyCycle_ShouldRejectEarlierPeriod()
    {
        var population = new PopulationManager();
        var economy = new EconomyManager(500m);
        economy.ProcessMonthlyCycle(population, 2);

        Assert.Throws<InvalidOperationException>(() => economy.ProcessMonthlyCycle(population, 1));
    }
}
