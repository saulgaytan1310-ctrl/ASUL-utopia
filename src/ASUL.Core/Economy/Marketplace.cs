using ASUL.Core.Population;

namespace ASUL.Core.Economy;

/// <summary>Market with explicit seller offers. Purchases transfer existing money and stock.</summary>
public sealed class Marketplace
{
    private readonly List<MarketTransaction> _transactions = [];
    private readonly List<MarketOffer> _offers = [];

    public IReadOnlyList<MarketTransaction> Transactions => _transactions.AsReadOnly();
    public IReadOnlyList<MarketOffer> Offers => _offers.AsReadOnly();
    public decimal TotalSales => _transactions.Sum(t => t.TotalPrice);

    /// <summary>Schedules or updates a seller's price for a specific effective period.</summary>
    public void PublishOffer(
        OrganizationManager organizations,
        EconomicOrganization seller,
        GoodType good,
        decimal unitPrice,
        int effectiveFromPeriod = 1)
    {
        ArgumentNullException.ThrowIfNull(organizations);
        ArgumentNullException.ThrowIfNull(seller);
        if (!ReferenceEquals(organizations.FindById(seller.Id), seller))
            throw new InvalidOperationException(
                "La organización vendedora debe estar registrada antes de publicar una oferta.");
        if (!Enum.IsDefined(good))
            throw new ArgumentOutOfRangeException(nameof(good));
        if (unitPrice <= 0m)
            throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (effectiveFromPeriod < 1)
            throw new ArgumentOutOfRangeException(nameof(effectiveFromPeriod));

        var offer = new MarketOffer(seller.Id, good, unitPrice, effectiveFromPeriod);
        int existingIndex = _offers.FindIndex(item =>
            item.SellerOrganizationId == seller.Id &&
            item.Good == good &&
            item.EffectiveFromPeriod == effectiveFromPeriod);
        if (existingIndex >= 0)
            _offers[existingIndex] = offer;
        else
            _offers.Add(offer);
    }

    /// <summary>Returns active offers with available stock, ordered by price and seller name.</summary>
    public IReadOnlyList<AvailableMarketOffer> GetAvailableOffers(
        OrganizationManager organizations, GoodType good, int period)
    {
        ArgumentNullException.ThrowIfNull(organizations);
        if (!Enum.IsDefined(good))
            throw new ArgumentOutOfRangeException(nameof(good));
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));

        // Each seller has one active price per good and period. Select the latest
        // schedule effective at the requested period without deleting prior prices.
        return _offers
            .Where(item => item.Good == good && item.EffectiveFromPeriod <= period)
            .GroupBy(item => item.SellerOrganizationId)
            .Select(group => group.OrderByDescending(item => item.EffectiveFromPeriod).First())
            .Select(item => new
            {
                Offer = item,
                Seller = organizations.FindById(item.SellerOrganizationId)
            })
            .Where(item => item.Seller is not null && item.Seller.GetStock(good) > 0m)
            .Select(item => new
            {
                Offer = new AvailableMarketOffer(
                    item.Offer.SellerOrganizationId, good, item.Offer.UnitPrice,
                    item.Seller!.GetStock(good)),
                SellerName = item.Seller!.Name
            })
            .OrderBy(item => item.Offer.UnitPrice)
            .ThenBy(item => item.SellerName, StringComparer.Ordinal)
            .ThenBy(item => item.Offer.SellerOrganizationId)
            .Select(item => item.Offer)
            .ToArray();
    }

    /// <summary>
    /// Purchases up to the requested quantity from the cheapest active offers.
    /// Partial purchases are allowed when cash or inventory is insufficient.
    /// </summary>
    public MarketPurchaseResult BuyFromBestOffers(
        Citizen buyer,
        OrganizationManager organizations,
        GoodType good,
        decimal requestedQuantity,
        int period)
    {
        ArgumentNullException.ThrowIfNull(buyer);
        ArgumentNullException.ThrowIfNull(organizations);
        if (!Enum.IsDefined(good))
            throw new ArgumentOutOfRangeException(nameof(good));
        if (requestedQuantity <= 0m)
            throw new ArgumentOutOfRangeException(nameof(requestedQuantity));
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));

        decimal remaining = requestedQuantity;
        decimal purchased = 0m;
        decimal spent = 0m;
        var completed = new List<MarketTransaction>();

        foreach (AvailableMarketOffer offer in GetAvailableOffers(organizations, good, period))
        {
            if (remaining <= 0m || buyer.Money <= 0m)
                break;

            EconomicOrganization seller = organizations.FindById(offer.SellerOrganizationId)!;
            decimal affordableQuantity = buyer.Money / offer.UnitPrice;
            decimal quantity = Math.Min(remaining, Math.Min(offer.AvailableQuantity, affordableQuantity));
            if (quantity <= 0m)
                continue;

            MarketTransaction? transaction = Buy(
                buyer, seller, good, quantity, offer.UnitPrice, period);
            if (transaction is null)
                continue;

            completed.Add(transaction);
            purchased = checked(purchased + transaction.Quantity);
            spent = checked(spent + transaction.TotalPrice);
            remaining -= transaction.Quantity;
        }

        return new MarketPurchaseResult(
            requestedQuantity, purchased, remaining, spent, completed);
    }

    public MarketTransaction? Buy(
        Citizen buyer,
        EconomicOrganization seller,
        GoodType good,
        decimal quantity,
        decimal unitPrice,
        int period)
    {
        ArgumentNullException.ThrowIfNull(buyer);
        ArgumentNullException.ThrowIfNull(seller);
        if (!Enum.IsDefined(good))
            throw new ArgumentOutOfRangeException(nameof(good));
        if (quantity <= 0m)
            throw new ArgumentOutOfRangeException(nameof(quantity));
        if (unitPrice <= 0m)
            throw new ArgumentOutOfRangeException(nameof(unitPrice));
        if (period < 1)
            throw new ArgumentOutOfRangeException(nameof(period));

        decimal totalPrice = checked(quantity * unitPrice);
        if (!seller.CanCompleteSale(good, quantity, totalPrice) || buyer.Money < totalPrice)
            return null;

        if (!buyer.SpendMoney(totalPrice))
            return null;
        if (!seller.TryCompleteSale(good, quantity, totalPrice))
        {
            buyer.ReceiveMoney(totalPrice);
            throw new InvalidOperationException("La venta dejó de estar disponible durante la transacción.");
        }

        var transaction = new MarketTransaction(
            Guid.NewGuid(), buyer.Id, seller.Id, good, quantity, unitPrice, totalPrice, period);
        _transactions.Add(transaction);
        return transaction;
    }

    internal void RestoreOffers(
        IEnumerable<MarketOffer> offers, OrganizationManager organizations)
    {
        ArgumentNullException.ThrowIfNull(offers);
        ArgumentNullException.ThrowIfNull(organizations);
        MarketOffer[] items = offers.ToArray();
        var keys = new HashSet<(Guid Seller, GoodType Good, int Period)>();
        foreach (MarketOffer offer in items)
        {
            if (offer.SellerOrganizationId == Guid.Empty || !Enum.IsDefined(offer.Good) ||
                offer.UnitPrice <= 0m || offer.EffectiveFromPeriod < 1 ||
                organizations.FindById(offer.SellerOrganizationId) is null ||
                !keys.Add((offer.SellerOrganizationId, offer.Good, offer.EffectiveFromPeriod)))
                throw new InvalidOperationException("El catálogo de ofertas contiene datos inválidos o duplicados.");
        }
        _offers.Clear();
        _offers.AddRange(items);
    }

    internal void RestoreTransactions(IEnumerable<MarketTransaction> transactions)
    {
        ArgumentNullException.ThrowIfNull(transactions);
        _transactions.Clear();
        foreach (MarketTransaction transaction in transactions)
        {
            if (transaction.Id == Guid.Empty || transaction.BuyerId == Guid.Empty ||
                transaction.SellerOrganizationId == Guid.Empty || !Enum.IsDefined(transaction.Good) ||
                transaction.Period < 1 || transaction.Quantity <= 0m ||
                transaction.UnitPrice <= 0m || transaction.TotalPrice != checked(transaction.Quantity * transaction.UnitPrice))
                throw new InvalidOperationException("El historial del mercado contiene una transacción inválida.");
            if (_transactions.Any(t => t.Id == transaction.Id))
                throw new InvalidOperationException("El historial contiene identificadores de transacción repetidos.");
            _transactions.Add(transaction);
        }
    }
}

public sealed record MarketOffer(
    Guid SellerOrganizationId, GoodType Good, decimal UnitPrice, int EffectiveFromPeriod);

public sealed record AvailableMarketOffer(
    Guid SellerOrganizationId, GoodType Good, decimal UnitPrice, decimal AvailableQuantity);

public sealed record MarketPurchaseResult(
    decimal RequestedQuantity,
    decimal PurchasedQuantity,
    decimal UnfilledQuantity,
    decimal TotalSpent,
    IReadOnlyList<MarketTransaction> Transactions);

public sealed record MarketTransaction(
    Guid Id,
    Guid BuyerId,
    Guid SellerOrganizationId,
    GoodType Good,
    decimal Quantity,
    decimal UnitPrice,
    decimal TotalPrice,
    int Period);
