using ASUL.Core.Economy;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class OrganizationTests
{
    [Fact]
    public void Organization_ShouldCreatePrivateCompany()
    {
        var organization = new EconomicOrganization("Empresa Agrícola", OrganizationType.PrivateCompany, 10000m);
        Assert.Equal("Empresa Agrícola", organization.Name);
        Assert.Equal(OrganizationType.PrivateCompany, organization.Type);
        Assert.Equal(10000m, organization.CashBalance);
        Assert.Equal(10000m, organization.CapitalContributed);
    }

    [Fact]
    public void Organization_ShouldCreateWorkerCooperative()
    {
        var organization = new EconomicOrganization("Cooperativa del Norte", OrganizationType.WorkerCooperative, 15000m);
        Assert.Equal(OrganizationType.WorkerCooperative, organization.Type);
        Assert.Equal(15000m, organization.CashBalance);
    }

    [Fact]
    public void ReceiveRevenue_ShouldIncreaseOrganizationBalance()
    {
        var organization = new EconomicOrganization("Empresa Agrícola", OrganizationType.PrivateCompany, 10000m);
        organization.ReceiveRevenue(5000m);
        Assert.Equal(15000m, organization.CashBalance);
        Assert.Equal(5000m, organization.TotalRevenue);
    }

    [Fact]
    public void PayExpense_ShouldDeductMoneyWhenFundsAreSufficient()
    {
        var organization = new EconomicOrganization("Cooperativa del Norte", OrganizationType.WorkerCooperative, 10000m);
        bool result = organization.PayExpense(3000m);
        Assert.True(result);
        Assert.Equal(7000m, organization.CashBalance);
        Assert.Equal(3000m, organization.TotalExpenses);
    }

    [Fact]
    public void PayExpense_ShouldNotChangeBalanceWhenFundsAreInsufficient()
    {
        var organization = new EconomicOrganization("Empresa Agrícola", OrganizationType.PrivateCompany, 2000m);
        bool result = organization.PayExpense(5000m);
        Assert.False(result);
        Assert.Equal(2000m, organization.CashBalance);
        Assert.Equal(0m, organization.TotalExpenses);
    }

    [Fact]
    public void TryProduce_ShouldDeductProductionCostAndAddStock()
    {
        var organization = new EconomicOrganization("Cooperativa Alimentaria", OrganizationType.WorkerCooperative, 1000m);
        bool result = organization.TryProduce(GoodType.Food, 20m, 10m);
        Assert.True(result);
        Assert.Equal(800m, organization.CashBalance);
        Assert.Equal(200m, organization.TotalExpenses);
        Assert.Equal(20m, organization.GetStock(GoodType.Food));
        Assert.Equal(20m, organization.TotalUnitsProduced);
    }

    [Fact]
    public void TryProduce_ShouldNotCreateStockWithoutEnoughCash()
    {
        var organization = new EconomicOrganization("Taller", OrganizationType.PrivateCompany, 50m);
        bool result = organization.TryProduce(GoodType.Tools, 10m, 10m);
        Assert.False(result);
        Assert.Equal(50m, organization.CashBalance);
        Assert.Equal(0m, organization.GetStock(GoodType.Tools));
    }

    [Fact]
    public void OrganizationManager_ShouldRejectDuplicateNamesIgnoringCase()
    {
        var manager = new OrganizationManager();
        manager.AddOrganization(new EconomicOrganization("Mercado Norte", OrganizationType.PrivateCompany, 100m));
        Assert.Throws<InvalidOperationException>(() =>
            manager.AddOrganization(new EconomicOrganization("MERCADO NORTE", OrganizationType.WorkerCooperative, 100m)));
    }
    [Fact]
    public void OrganizationManager_ShouldCountPrivateCooperativeAndPublicOrganizations()
    {
        var manager = new OrganizationManager();
        manager.AddOrganization(new EconomicOrganization("Empresa", OrganizationType.PrivateCompany, 100m));
        manager.AddOrganization(new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 100m));
        manager.AddOrganization(new EconomicOrganization("Agua Pública", OrganizationType.PublicEnterprise, 100m));

        Assert.Equal(3, manager.TotalOrganizations);
        Assert.Equal(1, manager.PrivateCompanyCount);
        Assert.Equal(1, manager.WorkerCooperativeCount);
        Assert.Equal(1, manager.PublicEnterpriseCount);
    }

}
