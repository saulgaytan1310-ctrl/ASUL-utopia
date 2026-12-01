namespace ASUL.Core.Economy;

/// <summary>Tracks money transferred from the common treasury to essential public services.</summary>
public sealed class PublicBudgetManager
{
    private readonly Dictionary<PublicServiceType, decimal> _spending = new();

    public decimal AvailableBalance { get; private set; }
    public decimal TotalReceived { get; private set; }
    public decimal TotalSpent { get; private set; }
    public IReadOnlyDictionary<PublicServiceType, decimal> SpendingByService =>
        new Dictionary<PublicServiceType, decimal>(_spending);

    internal void ReceiveFunds(decimal amount)
    {
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        decimal newAvailableBalance = checked(AvailableBalance + amount);
        decimal newTotalReceived = checked(TotalReceived + amount);
        AvailableBalance = newAvailableBalance;
        TotalReceived = newTotalReceived;
    }

    public bool Spend(PublicServiceType service, decimal amount)
    {
        if (!Enum.IsDefined(service))
            throw new ArgumentOutOfRangeException(nameof(service));
        if (amount <= 0m)
            throw new ArgumentOutOfRangeException(nameof(amount));
        if (AvailableBalance < amount)
            return false;

        decimal newTotalSpent = checked(TotalSpent + amount);
        decimal newServiceTotal = checked((_spending.TryGetValue(service, out decimal current) ? current : 0m) + amount);
        AvailableBalance -= amount;
        TotalSpent = newTotalSpent;
        _spending[service] = newServiceTotal;
        return true;
    }

    internal void RestoreState(
        decimal availableBalance,
        decimal totalReceived,
        decimal totalSpent,
        IEnumerable<ServiceSpendingSnapshot> spending)
    {
        if (availableBalance < 0m || totalReceived < 0m || totalSpent < 0m)
            throw new ArgumentOutOfRangeException(nameof(availableBalance));
        ArgumentNullException.ThrowIfNull(spending);
        if (totalReceived < totalSpent || availableBalance != totalReceived - totalSpent)
            throw new InvalidOperationException("El balance del presupuesto público no coincide con sus movimientos.");

        _spending.Clear();
        foreach (ServiceSpendingSnapshot item in spending)
        {
            if (!Enum.IsDefined(item.Service) || item.Amount < 0m || _spending.ContainsKey(item.Service))
                throw new InvalidOperationException("El historial de gasto público contiene datos inválidos.");
            _spending.Add(item.Service, item.Amount);
        }

        if (_spending.Values.Sum() != totalSpent)
            throw new InvalidOperationException("El gasto por servicio no coincide con el gasto total.");

        AvailableBalance = availableBalance;
        TotalReceived = totalReceived;
        TotalSpent = totalSpent;
    }
}

public sealed record ServiceSpendingSnapshot(PublicServiceType Service, decimal Amount);
