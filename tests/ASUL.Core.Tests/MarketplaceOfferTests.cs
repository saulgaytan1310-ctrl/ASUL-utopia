using ASUL.Core.Economy;
using ASUL.Core.Population;
using Xunit;

namespace ASUL.Core.Tests;

public sealed class MarketplaceOfferTests
{
    [Fact]
    public void BuyFromBestOffers_ShouldUseCheapestSellerFirst()
    {
        var buyer = new Citizen("Alex", 30, "Agricultura", 100m);
        var expensive = CreateSeller("Empresa cara", 1000m, 10m, 25m);
        var affordable = CreateSeller("Cooperativa", 1000m, 10m, 10m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(expensive);
        organizations.AddOrganization(affordable);
        var market = new Marketplace();
        market.PublishOffer(organizations, expensive, GoodType.Food, 25m);
        market.PublishOffer(organizations, affordable, GoodType.Food, 10m);

        MarketPurchaseResult result = market.BuyFromBestOffers(
            buyer, organizations, GoodType.Food, 3m, 1);

        Assert.Equal(3m, result.PurchasedQuantity);
        Assert.Equal(0m, result.UnfilledQuantity);
        Assert.Equal(30m, result.TotalSpent);
        Assert.Equal(70m, buyer.Money);
        Assert.Equal(7m, affordable.GetStock(GoodType.Food));
        Assert.Equal(10m, expensive.GetStock(GoodType.Food));
        Assert.Single(result.Transactions);
        Assert.Equal(10m, result.Transactions[0].UnitPrice);
    }

    [Fact]
    public void BuyFromBestOffers_ShouldAllowPartialPurchaseWhenCashIsInsufficient()
    {
        var buyer = new Citizen("Alex", 30, "Agricultura", 15m);
        var seller = CreateSeller("Cooperativa", 100m, 10m, 10m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 10m);

        MarketPurchaseResult result = market.BuyFromBestOffers(
            buyer, organizations, GoodType.Food, 2m, 1);

        Assert.Equal(1.5m, result.PurchasedQuantity);
        Assert.Equal(0.5m, result.UnfilledQuantity);
        Assert.Equal(15m, result.TotalSpent);
        Assert.Equal(0m, buyer.Money);
    }

    [Fact]
    public void BuyFromBestOffers_ShouldNotCreateTransactionWhenNoStockExists()
    {
        var buyer = new Citizen("Alex", 30, "Agricultura", 100m);
        var seller = new EconomicOrganization("Cooperativa", OrganizationType.WorkerCooperative, 100m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 10m);

        MarketPurchaseResult result = market.BuyFromBestOffers(
            buyer, organizations, GoodType.Food, 1m, 1);

        Assert.Equal(0m, result.PurchasedQuantity);
        Assert.Equal(1m, result.UnfilledQuantity);
        Assert.Empty(result.Transactions);
        Assert.Equal(100m, buyer.Money);
    }

    [Fact]
    public void PublishOffer_ShouldPreserveEarlierPriceWhenSchedulingFuturePrice()
    {
        var seller = CreateSeller("Cooperativa", 100m, 5m, 1m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 20m, 1);
        market.PublishOffer(organizations, seller, GoodType.Food, 15m, 2);

        Assert.Equal(2, market.Offers.Count);
        AvailableMarketOffer currentOffer = Assert.Single(
            market.GetAvailableOffers(organizations, GoodType.Food, 1));
        AvailableMarketOffer futureOffer = Assert.Single(
            market.GetAvailableOffers(organizations, GoodType.Food, 2));

        Assert.Equal(20m, currentOffer.UnitPrice);
        Assert.Equal(15m, futureOffer.UnitPrice);
    }

    [Fact]
    public void PublishOffer_ShouldUpdateOnlyTheSameEffectivePeriod()
    {
        var seller = CreateSeller("Cooperativa", 100m, 5m, 1m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 20m, 1);
        market.PublishOffer(organizations, seller, GoodType.Food, 18m, 1);
        market.PublishOffer(organizations, seller, GoodType.Food, 15m, 2);

        Assert.Equal(2, market.Offers.Count);
        Assert.Equal(18m, Assert.Single(
            market.GetAvailableOffers(organizations, GoodType.Food, 1)).UnitPrice);
        Assert.Equal(15m, Assert.Single(
            market.GetAvailableOffers(organizations, GoodType.Food, 2)).UnitPrice);
    }

    [Fact]
    public void PublishOffer_ShouldRejectSellerNotRegisteredInOrganizationManager()
    {
        var seller = CreateSeller("Proveedor externo", 100m, 2m, 1m);
        var market = new Marketplace();

        Assert.Throws<InvalidOperationException>(() =>
            market.PublishOffer(
                new OrganizationManager(), seller, GoodType.Food, 10m));

        Assert.Empty(market.Offers);
    }

    [Fact]
    public void PublishOffer_ShouldRejectDifferentObjectWithRegisteredSellerId()
    {
        Guid sellerId = Guid.NewGuid();
        var registeredSeller = new EconomicOrganization(
            "Cooperativa registrada", OrganizationType.WorkerCooperative, 100m, sellerId);
        var unregisteredCopy = CreateSellerWithId(
            "Copia de cooperativa", 100m, 2m, 1m, sellerId);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(registeredSeller);
        var market = new Marketplace();

        Assert.Throws<InvalidOperationException>(() =>
            market.PublishOffer(organizations, unregisteredCopy, GoodType.Food, 10m));

        Assert.Empty(market.Offers);
    }

    [Fact]
    public void GetAvailableOffers_ShouldUseSellerNameToBreakEqualPriceTies()
    {
        var firstSeller = CreateSeller("Beta", 100m, 2m, 1m);
        var secondSeller = CreateSeller("Alfa", 100m, 2m, 1m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(firstSeller);
        organizations.AddOrganization(secondSeller);
        var market = new Marketplace();
        market.PublishOffer(organizations, firstSeller, GoodType.Food, 10m);
        market.PublishOffer(organizations, secondSeller, GoodType.Food, 10m);

        IReadOnlyList<AvailableMarketOffer> offers =
            market.GetAvailableOffers(organizations, GoodType.Food, 1);

        Assert.Equal(2, offers.Count);
        Assert.Equal(secondSeller.Id, offers[0].SellerOrganizationId);
        Assert.Equal(firstSeller.Id, offers[1].SellerOrganizationId);
    }

    [Fact]
    public void GetAvailableOffers_ShouldExcludeOffersBeforeTheirEffectivePeriod()
    {
        var seller = CreateSeller("Cooperativa", 100m, 5m, 1m);
        var organizations = new OrganizationManager();
        organizations.AddOrganization(seller);
        var market = new Marketplace();
        market.PublishOffer(organizations, seller, GoodType.Food, 10m, 2);

        Assert.Empty(market.GetAvailableOffers(organizations, GoodType.Food, 1));
        Assert.Single(market.GetAvailableOffers(organizations, GoodType.Food, 2));
    }

    private static EconomicOrganization CreateSellerWithId(
        string name, decimal capital, decimal quantity, decimal productionCost, Guid id)
    {
        var seller = new EconomicOrganization(
            name, OrganizationType.WorkerCooperative, capital, id);
        Assert.True(seller.TryProduce(GoodType.Food, quantity, productionCost));
        return seller;
    }

    private static EconomicOrganization CreateSeller(
        string name, decimal capital, decimal quantity, decimal productionCost)
    {
        var seller = new EconomicOrganization(name, OrganizationType.WorkerCooperative, capital);
        Assert.True(seller.TryProduce(GoodType.Food, quantity, productionCost));
        return seller;
    }
}
