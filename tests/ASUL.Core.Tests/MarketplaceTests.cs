using ASUL.Core.Economy;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class MarketplaceTests
{
    [Fact]
    public void Buy_ShouldTransferMoneyAndGoodsStock()
    {
        var buyer = new Citizen("Alex", 25, "Agricultura", 1000m);
        var seller = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 500m);
        Assert.True(seller.TryProduce(GoodType.Food, 10m, 10m));
        var market = new Marketplace();

        MarketTransaction? transaction = market.Buy(buyer, seller, GoodType.Food, 3m, 20m, 1);

        Assert.NotNull(transaction);
        Assert.Equal(940m, buyer.Money);
        Assert.Equal(460m, seller.CashBalance);
        Assert.Equal(7m, seller.GetStock(GoodType.Food));
        Assert.Equal(60m, seller.TotalRevenue);
        Assert.Equal(60m, market.TotalSales);
    }

    [Fact]
    public void Buy_ShouldFailWhenStockIsInsufficientWithoutChangingBalances()
    {
        var buyer = new Citizen("Alex", 25, "Comercio", 1000m);
        var seller = new EconomicOrganization("Tienda", OrganizationType.PrivateCompany, 100m);
        seller.TryProduce(GoodType.Clothing, 2m, 10m);
        var market = new Marketplace();

        MarketTransaction? transaction = market.Buy(buyer, seller, GoodType.Clothing, 3m, 20m, 1);

        Assert.Null(transaction);
        Assert.Equal(1000m, buyer.Money);
        Assert.Equal(80m, seller.CashBalance);
        Assert.Equal(2m, seller.GetStock(GoodType.Clothing));
    }

    [Fact]
    public void Buy_ShouldFailWhenBuyerCannotAffordPurchase()
    {
        var buyer = new Citizen("Alex", 25, "Comercio", 10m);
        var seller = new EconomicOrganization("Tienda", OrganizationType.PrivateCompany, 100m);
        seller.TryProduce(GoodType.Tools, 2m, 10m);
        var market = new Marketplace();

        MarketTransaction? transaction = market.Buy(buyer, seller, GoodType.Tools, 1m, 20m, 1);

        Assert.Null(transaction);
        Assert.Equal(10m, buyer.Money);
        Assert.Equal(80m, seller.CashBalance);
        Assert.Equal(2m, seller.GetStock(GoodType.Tools));
    }

    [Fact]
    public void Buy_ShouldRecordBuyerSellerAndPeriod()
    {
        var buyer = new Citizen("María", 30, "Educación", 100m);
        var seller = new EconomicOrganization("Huerto", OrganizationType.WorkerCooperative, 100m);
        seller.TryProduce(GoodType.AgriculturalProduce, 2m, 5m);
        var market = new Marketplace();

        MarketTransaction? transaction = market.Buy(buyer, seller, GoodType.AgriculturalProduce, 1m, 10m, 3);

        Assert.NotNull(transaction);
        Assert.Equal(buyer.Id, transaction!.BuyerId);
        Assert.Equal(seller.Id, transaction.SellerOrganizationId);
        Assert.Equal(3, transaction.Period);
    }

    [Fact]
    public void Buy_ShouldRejectInvalidPeriod()
    {
        var buyer = new Citizen("Alex", 25, "Comercio", 100m);
        var seller = new EconomicOrganization("Tienda", OrganizationType.PrivateCompany, 100m);
        Assert.Throws<ArgumentOutOfRangeException>(() =>
            new Marketplace().Buy(buyer, seller, GoodType.Food, 1m, 5m, 0));
    }
}
