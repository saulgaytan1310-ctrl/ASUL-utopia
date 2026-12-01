using ASUL.Core.Economy;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class PublicBudgetTests
{
    [Fact]
    public void TransferToPublicBudget_ShouldMoveFundsWithoutCreatingMoney()
    {
        var economy = new EconomyManager(500m);
        var budget = new PublicBudgetManager();
        economy.AddFunds(5000m);

        bool transferred = economy.TransferToPublicBudget(budget, 3000m);

        Assert.True(transferred);
        Assert.Equal(2000m, economy.TreasuryBalance);
        Assert.Equal(3000m, budget.AvailableBalance);
        Assert.Equal(3000m, budget.TotalReceived);
    }

    [Fact]
    public void TransferToPublicBudget_ShouldFailWhenTreasuryIsInsufficient()
    {
        var economy = new EconomyManager(500m);
        var budget = new PublicBudgetManager();
        economy.AddFunds(1000m);

        bool transferred = economy.TransferToPublicBudget(budget, 1500m);

        Assert.False(transferred);
        Assert.Equal(1000m, economy.TreasuryBalance);
        Assert.Equal(0m, budget.AvailableBalance);
    }

    [Fact]
    public void PublicBudget_ShouldTrackSpendingByEssentialService()
    {
        var economy = new EconomyManager(500m);
        var budget = new PublicBudgetManager();
        economy.AddFunds(5000m);
        economy.TransferToPublicBudget(budget, 3000m);

        Assert.True(budget.Spend(PublicServiceType.BasicHealthcare, 1200m));
        Assert.True(budget.Spend(PublicServiceType.Water, 300m));

        Assert.Equal(1500m, budget.AvailableBalance);
        Assert.Equal(1500m, budget.TotalSpent);
        Assert.Equal(1200m, budget.SpendingByService[PublicServiceType.BasicHealthcare]);
        Assert.Equal(300m, budget.SpendingByService[PublicServiceType.Water]);
    }

    [Fact]
    public void PublicBudget_ShouldNotSpendMoreThanAvailableBalance()
    {
        var economy = new EconomyManager(500m);
        var budget = new PublicBudgetManager();
        economy.AddFunds(1000m);
        economy.TransferToPublicBudget(budget, 500m);

        bool spent = budget.Spend(PublicServiceType.SocialHousing, 600m);

        Assert.False(spent);
        Assert.Equal(500m, budget.AvailableBalance);
        Assert.Equal(0m, budget.TotalSpent);
    }
}
