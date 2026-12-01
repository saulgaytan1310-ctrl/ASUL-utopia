using System.Collections.ObjectModel;

namespace ASUL.Core.Economy;

/// <summary>
/// A private company or worker cooperative. Cash, production costs, stock and sales
/// are recorded separately so the organization cannot sell stock it does not own
/// or spend funds it does not have.
/// </summary>
public sealed class EconomicOrganization
{
    private readonly Dictionary<GoodType, decimal> _inventory = new();

    public Guid Id { get; private set; }
    public string Name { get; private set; }
    public OrganizationType Type { get; private set; }
    public decimal CashBalance { get; private set; }
    public decimal CapitalContributed { get; private set; }
    public decimal TotalRevenue { get; private set; }
    public decimal TotalExpenses { get; private set; }
    public decimal TotalWagesPaid { get; private set; }
    public decimal NetResult => TotalRevenue - TotalExpenses;
    public decimal TotalUnitsProduced { get; private set; }
    public decimal TotalUnitsSold { get; private set; }
    public IReadOnlyDictionary<GoodType, decimal> Inventory =>
        new ReadOnlyDictionary<GoodType, decimal>(new Dictionary<GoodType, decimal>(_inventory));

    public EconomicOrganization(
        string name,
        OrganizationType type,
        decimal initialCapital,
        Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("El nombre de la organización es obligatorio.", nameof(name));
        if (!Enum.IsDefined(type))
            throw new ArgumentOutOfRangeException(nameof(type));
        if (initialCapital < 0m)
            throw new ArgumentOutOfRangeException(nameof(initialCapital));

        Id = id ?? Guid.NewGuid();
        if (Id == Guid.Empty)
            throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));

        Name = name.Trim();
        Type = type;
        CashBalance = initialCapital;
        CapitalContributed = initialCapital;
    }

    public void AddCapital(decimal amount)
    {
        ValidatePositive(amount, nameof(amount));
        decimal newCashBalance = checked(CashBalance + amount);
        decimal newCapital = checked(CapitalContributed + amount);
        CashBalance = newCashBalance;
        CapitalContributed = newCapital;
    }

    public void ReceiveRevenue(decimal amount)
    {
        ValidatePositive(amount, nameof(amount));
        decimal newCashBalance = checked(CashBalance + amount);
        decimal newRevenue = checked(TotalRevenue + amount);
        CashBalance = newCashBalance;
        TotalRevenue = newRevenue;
    }

    public bool PayExpense(decimal amount)
    {
        ValidatePositive(amount, nameof(amount));
        if (CashBalance < amount)
            return false;

        decimal newExpenses = checked(TotalExpenses + amount);
        CashBalance -= amount;
        TotalExpenses = newExpenses;
        return true;
    }

    public bool PayWages(decimal amount)
    {
        ValidatePositive(amount, nameof(amount));
        decimal newWagesPaid = checked(TotalWagesPaid + amount);
        if (!PayExpense(amount))
            return false;
        TotalWagesPaid = newWagesPaid;
        return true;
    }

    public bool TryProduce(GoodType good, decimal quantity, decimal unitProductionCost)
    {
        ValidateGood(good);
        ValidatePositive(quantity, nameof(quantity));
        ValidatePositive(unitProductionCost, nameof(unitProductionCost));
        decimal totalCost = checked(quantity * unitProductionCost);
        if (CashBalance < totalCost)
            return false;
        decimal newExpenses = checked(TotalExpenses + totalCost);
        decimal newStock = checked(GetStock(good) + quantity);
        decimal newTotalProduced = checked(TotalUnitsProduced + quantity);

        CashBalance -= totalCost;
        TotalExpenses = newExpenses;
        _inventory[good] = newStock;
        TotalUnitsProduced = newTotalProduced;
        return true;
    }

    public decimal GetStock(GoodType good)
    {
        ValidateGood(good);
        return _inventory.TryGetValue(good, out decimal quantity) ? quantity : 0m;
    }

    public bool CanSell(GoodType good, decimal quantity)
    {
        ValidateGood(good);
        if (quantity <= 0m)
            return false;
        return GetStock(good) >= quantity;
    }

    internal bool CanCompleteSale(GoodType good, decimal quantity, decimal totalPrice)
    {
        if (!CanSell(good, quantity) || totalPrice <= 0m)
            return false;
        _ = checked(CashBalance + totalPrice);
        _ = checked(TotalRevenue + totalPrice);
        _ = checked(TotalUnitsSold + quantity);
        return true;
    }

    internal bool TryCompleteSale(GoodType good, decimal quantity, decimal totalPrice)
    {
        ValidateGood(good);
        ValidatePositive(quantity, nameof(quantity));
        ValidatePositive(totalPrice, nameof(totalPrice));
        if (!CanCompleteSale(good, quantity, totalPrice))
            return false;

        decimal remaining = GetStock(good) - quantity;
        decimal newCashBalance = CashBalance + totalPrice;
        decimal newRevenue = TotalRevenue + totalPrice;
        decimal newUnitsSold = TotalUnitsSold + quantity;
        if (remaining == 0m)
            _inventory.Remove(good);
        else
            _inventory[good] = remaining;

        CashBalance = newCashBalance;
        TotalRevenue = newRevenue;
        TotalUnitsSold = newUnitsSold;
        return true;
    }

    internal void RestoreAccounting(
        decimal cashBalance,
        decimal capitalContributed,
        decimal totalRevenue,
        decimal totalExpenses,
        decimal totalWagesPaid,
        decimal totalUnitsProduced,
        decimal totalUnitsSold,
        IEnumerable<InventoryEntry> inventory)
    {
        if (cashBalance < 0m || capitalContributed < 0m || totalRevenue < 0m ||
            totalExpenses < 0m || totalWagesPaid < 0m || totalUnitsProduced < 0m || totalUnitsSold < 0m)
            throw new ArgumentOutOfRangeException(nameof(cashBalance), "El estado financiero contiene valores negativos.");
        ArgumentNullException.ThrowIfNull(inventory);
        if (totalWagesPaid > totalExpenses)
            throw new InvalidOperationException("La nómina acumulada no puede superar los gastos acumulados.");
        if (checked(capitalContributed + totalRevenue - totalExpenses) != cashBalance)
            throw new InvalidOperationException("El saldo de la organización no coincide con su capital, ingresos y gastos.");

        CashBalance = cashBalance;
        CapitalContributed = capitalContributed;
        TotalRevenue = totalRevenue;
        TotalExpenses = totalExpenses;
        TotalWagesPaid = totalWagesPaid;
        TotalUnitsProduced = totalUnitsProduced;
        TotalUnitsSold = totalUnitsSold;
        _inventory.Clear();

        foreach (InventoryEntry entry in inventory)
        {
            ValidateGood(entry.Good);
            if (entry.Quantity <= 0m || _inventory.ContainsKey(entry.Good))
                throw new InvalidOperationException("El inventario guardado contiene una cantidad inválida o repetida.");
            _inventory.Add(entry.Good, entry.Quantity);
        }
        if (checked(totalUnitsProduced - totalUnitsSold) != _inventory.Values.Sum())
            throw new InvalidOperationException("Las existencias no coinciden con las unidades producidas y vendidas.");
    }

    private static void ValidatePositive(decimal amount, string parameterName)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(parameterName, "La cantidad debe ser mayor que cero.");
    }

    private static void ValidateGood(GoodType good)
    {
        if (!Enum.IsDefined(good))
            throw new ArgumentOutOfRangeException(nameof(good));
    }
}

public sealed record InventoryEntry(GoodType Good, decimal Quantity);
