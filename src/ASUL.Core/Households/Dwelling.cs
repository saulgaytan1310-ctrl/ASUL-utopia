namespace ASUL.Core.Households;

public enum DwellingTenure { Public, Cooperative, Private, Community }

/// <summary>A physical dwelling unit that can host more than one voluntary household.</summary>
public sealed class Dwelling
{
    private readonly HashSet<Guid> _householdIds = [];
    public Guid Id { get; }
    public string Name { get; }
    public string NeighborhoodName { get; }
    public DwellingTenure Tenure { get; }
    public int Capacity { get; }
    public int Occupancy { get; private set; }
    public IReadOnlySet<Guid> HouseholdIds => _householdIds.ToHashSet();
    public bool HasSpace => Occupancy < Capacity;

    public Dwelling(string name, string neighborhoodName, DwellingTenure tenure, int capacity, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("La vivienda necesita un nombre.", nameof(name));
        if (string.IsNullOrWhiteSpace(neighborhoodName)) throw new ArgumentException("El barrio de la vivienda es obligatorio.", nameof(neighborhoodName));
        if (capacity <= 0) throw new ArgumentOutOfRangeException(nameof(capacity));
        if (!Enum.IsDefined(tenure)) throw new ArgumentOutOfRangeException(nameof(tenure));
        Id = id ?? Guid.NewGuid();
        if (Id == Guid.Empty) throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));
        Name = name.Trim(); NeighborhoodName = neighborhoodName.Trim(); Tenure = tenure; Capacity = capacity;
    }

    internal void AddHousehold(Guid householdId, int memberCount)
    {
        if (householdId == Guid.Empty || memberCount <= 0) throw new ArgumentOutOfRangeException(nameof(memberCount));
        if (_householdIds.Contains(householdId)) throw new InvalidOperationException("El hogar ya ocupa esta vivienda.");
        if (memberCount > Capacity - Occupancy) throw new InvalidOperationException("La vivienda no tiene capacidad suficiente.");
        _householdIds.Add(householdId); Occupancy = checked(Occupancy + memberCount);
    }

    internal bool RemoveHousehold(Guid householdId, int memberCount)
    {
        if (!_householdIds.Remove(householdId)) return false;
        Occupancy -= memberCount;
        if (Occupancy < 0) throw new InvalidOperationException("La ocupación de la vivienda quedó inconsistente.");
        return true;
    }

    internal void RestoreOccupants(IEnumerable<Guid> householdIds, int occupancy)
    {
        ArgumentNullException.ThrowIfNull(householdIds);
        if (occupancy < 0 || occupancy > Capacity) throw new InvalidOperationException("La ocupación guardada supera la capacidad de la vivienda.");
        foreach (Guid id in householdIds)
            if (id == Guid.Empty || !_householdIds.Add(id)) throw new InvalidOperationException("La vivienda contiene hogares repetidos o inválidos.");
        if ((_householdIds.Count == 0) != (occupancy == 0)) throw new InvalidOperationException("La ocupación guardada no coincide con los hogares asignados.");
        Occupancy = occupancy;
    }
}
