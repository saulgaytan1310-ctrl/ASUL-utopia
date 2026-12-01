using ASUL.Core.Economy;
using ASUL.Core.Population;
using ASUL.Core.Simulation;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class LaborMarketTests
{
    [Fact]
    public void Hire_ShouldRegisterContractAndAssignEmployer()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 100m);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 10000m);
        var market = new LaborMarket();

        EmploymentContract contract = market.Hire(citizen, organization, 8000m, weeklyHours: 40);

        Assert.True(contract.IsActive);
        Assert.Equal(organization.Id, citizen.EmployerOrganizationId);
        Assert.Equal(1, market.ActiveEmploymentCount);
    }

    [Fact]
    public void Hire_ShouldRejectCitizenUnder18()
    {
        var citizen = new Citizen("Sam", 17, "Estudiante", 0m);
        var organization = new EconomicOrganization("Taller", OrganizationType.PrivateCompany, 10000m);
        Assert.Throws<InvalidOperationException>(() => new LaborMarket().Hire(citizen, organization, 5000m));
    }

    [Fact]
    public void Hire_ShouldRejectSecondActiveContract()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 100m);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 10000m);
        var market = new LaborMarket();
        market.Hire(citizen, organization, 8000m);
        Assert.Throws<InvalidOperationException>(() => market.Hire(citizen, organization, 9000m));
    }

    [Fact]
    public void Payroll_ShouldDebitOrganizationAndCreditCitizen()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 100m);
        var population = new PopulationManager();
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 10000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var market = new LaborMarket();
        market.Hire(citizen, organization, 2000m);

        PayrollReport report = market.PayMonthlyPayroll(population, organizations, 1);

        Assert.Equal(2000m, report.TotalPaid);
        Assert.Equal(8000m, organization.CashBalance);
        Assert.Equal(2100m, citizen.Money);
        Assert.Equal(2000m, citizen.TaxableIncomeForPeriod(1));
        Assert.Equal(0m, report.OutstandingWageArrears);
    }

    [Fact]
    public void Payroll_ShouldCarryArrearsWhenOrganizationCannotPayFullSalary()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m);
        var population = new PopulationManager();
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 3000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var market = new LaborMarket();
        EmploymentContract contract = market.Hire(citizen, organization, 5000m);

        PayrollReport report = market.PayMonthlyPayroll(population, organizations, 1);

        Assert.Equal(3000m, report.TotalPaid);
        Assert.Equal(2000m, contract.SalaryArrears);
        Assert.Equal(3000m, citizen.EmploymentIncomeThisPeriod);
        Assert.Equal(0m, organization.CashBalance);
    }

    [Fact]
    public void Payroll_ShouldNotPayTwiceInSamePeriod()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m);
        var population = new PopulationManager();
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 10000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var market = new LaborMarket();
        market.Hire(citizen, organization, 2000m);

        market.PayMonthlyPayroll(population, organizations, 1);
        PayrollReport secondRun = market.PayMonthlyPayroll(population, organizations, 1);

        Assert.Equal(0m, secondRun.TotalPaid);
        Assert.Equal(2000m, citizen.Money);
        Assert.Equal(8000m, organization.CashBalance);
    }

    [Fact]
    public void DismissBeforeMonthEnd_ShouldPreserveSalaryForTheCoveredMonth()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m);
        var population = new PopulationManager();
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization(
            "Huerto", OrganizationType.WorkerCooperative, 5000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var market = new LaborMarket();
        EmploymentContract contract = market.Hire(citizen, organization, 2000m, startPeriod: 1);

        Assert.True(market.Dismiss(citizen, period: 1));
        PayrollReport currentMonth = market.PayMonthlyPayroll(population, organizations, 1);
        PayrollReport followingMonth = market.PayMonthlyPayroll(population, organizations, 2);

        Assert.Equal(2000m, currentMonth.TotalPaid);
        Assert.Equal(2000m, citizen.Money);
        Assert.Equal(0m, followingMonth.TotalPaid);
        Assert.False(contract.IsActive);
        Assert.Equal(1, contract.EndPeriod);
    }

    [Fact]
    public void RemovedCitizen_ShouldBeBlockedUntilTerminatedContractFinalSalaryIsProcessed()
    {
        var simulation = new SimulationEngine(seed: 33, initialPopulation: 0);
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m);
        simulation.Population.AddCitizen(citizen);
        simulation.Neighborhoods.AssignCitizen(
            simulation.Neighborhoods.Neighborhoods[0].Id, citizen);
        var organization = new EconomicOrganization(
            "Huerto", OrganizationType.WorkerCooperative, 5000m);
        simulation.Organizations.AddOrganization(organization);
        simulation.LaborMarket.Hire(
            simulation.Population, simulation.Organizations, citizen.Id,
            organization.Id, 2000m, startPeriod: 1);

        Assert.True(simulation.LaborMarket.Dismiss(citizen, period: 1));
        Assert.Throws<InvalidOperationException>(() => simulation.RemoveCitizen(citizen.Id));

        simulation.Start();
        for (int day = 0; day < 30; day++)
            simulation.AdvanceDay();
        simulation.Pause();

        Assert.Equal(2000m, citizen.Money);
        Assert.True(simulation.RemoveCitizen(citizen.Id));
    }

    [Fact]
    public void Dismiss_ShouldClearEmployerAndPreserveUnpaidWages()
    {
        var citizen = new Citizen("Alex", 25, "Agricultura", 0m);
        var population = new PopulationManager();
        population.AddCitizen(citizen);
        var organization = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 1000m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(organization);
        var market = new LaborMarket();
        EmploymentContract contract = market.Hire(citizen, organization, 2000m);
        market.PayMonthlyPayroll(population, organizations, 1);

        Assert.True(market.Dismiss(citizen, 1));
        organization.AddCapital(1000m);
        Assert.Null(citizen.EmployerOrganizationId);
        Assert.Equal(1000m, contract.SalaryArrears);

        PayrollReport laterPayment = market.PayMonthlyPayroll(population, organizations, 2);
        Assert.Equal(1000m, laterPayment.TotalPaid);
        Assert.Equal(0m, contract.SalaryArrears);
        Assert.False(contract.IsActive);
    }
}
