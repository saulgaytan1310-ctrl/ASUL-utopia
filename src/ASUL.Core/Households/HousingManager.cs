namespace ASUL.Core.Households;

public sealed class HousingManager
{
    private readonly List<Dwelling> _dwellings = [];
    private readonly Dictionary<Guid, Guid> _householdDwelling = [];
    public IReadOnlyList<Dwelling> Dwellings => _dwellings.AsReadOnly();
    public int TotalCapacity => _dwellings.Sum(d => d.Capacity);
    public int OccupiedPlaces => _dwellings.Sum(d => d.Occupancy);
    public int VacantPlaces => TotalCapacity - OccupiedPlaces;

    public void Register(Dwelling dwelling)
    {
        ArgumentNullException.ThrowIfNull(dwelling);
        if (_dwellings.Any(d => d.Id == dwelling.Id)) throw new InvalidOperationException("La vivienda ya está registrada.");
        _dwellings.Add(dwelling);
    }

    public bool AssignHousehold(Household household, Guid dwellingId)
    {
        ArgumentNullException.ThrowIfNull(household);
        Dwelling dwelling = Find(dwellingId) ?? throw new KeyNotFoundException("No se encontró la vivienda.");
        if (household.MemberCount == 0) throw new InvalidOperationException("No se puede asignar un hogar vacío.");
        if (_householdDwelling.TryGetValue(household.Id, out Guid oldId) && oldId == dwellingId) return true;
        if (household.MemberCount > dwelling.Capacity - dwelling.Occupancy) return false;
        if (_householdDwelling.TryGetValue(household.Id, out oldId))
        {
            Dwelling old = Find(oldId)!;
            old.RemoveHousehold(household.Id, household.MemberCount);
            _householdDwelling.Remove(household.Id);
        }
        dwelling.AddHousehold(household.Id, household.MemberCount);
        _householdDwelling.Add(household.Id, dwellingId);
        return true;
    }

    public bool RemoveHousehold(Household household)
    {
        ArgumentNullException.ThrowIfNull(household);
        if (!_householdDwelling.Remove(household.Id, out Guid dwellingId)) return false;
        return Find(dwellingId)!.RemoveHousehold(household.Id, household.MemberCount);
    }

    public Dwelling? Find(Guid id) => _dwellings.FirstOrDefault(d => d.Id == id);
    public Dwelling? FindDwellingForHousehold(Guid householdId) => _householdDwelling.TryGetValue(householdId, out Guid id) ? Find(id) : null;

    public HousingManagerSnapshot CreateSnapshot() => new(
        _dwellings.Select(d => new DwellingSnapshot(d.Id, d.Name, d.NeighborhoodName, d.Tenure, d.Capacity, d.Occupancy, d.HouseholdIds.Order().ToArray())).ToArray(),
        _householdDwelling.ToDictionary(x => x.Key, x => x.Value));

    public void Restore(HousingManagerSnapshot snapshot, HouseholdManager households)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(households);
        _dwellings.Clear(); _householdDwelling.Clear();
        foreach (DwellingSnapshot item in snapshot.Dwellings)
        {
            var dwelling = new Dwelling(item.Name, item.NeighborhoodName, item.Tenure, item.Capacity, item.Id);
            dwelling.RestoreOccupants(item.HouseholdIds, item.Occupancy);
            Register(dwelling);
        }
        foreach (var item in snapshot.HouseholdDwelling)
        {
            Household household = households.Find(item.Key) ?? throw new InvalidOperationException("Una vivienda referencia un hogar inexistente.");
            Dwelling dwelling = Find(item.Value) ?? throw new InvalidOperationException("Un hogar referencia una vivienda inexistente.");
            if (!dwelling.HouseholdIds.Contains(household.Id)) throw new InvalidOperationException("La relación hogar-vivienda no coincide en el guardado.");
            if (!_householdDwelling.TryAdd(item.Key, item.Value)) throw new InvalidOperationException("Un hogar está asignado a más de una vivienda.");
        }
        foreach (Dwelling dwelling in _dwellings)
        {
            int expected = dwelling.HouseholdIds.Sum(id => households.Find(id)?.MemberCount ?? throw new InvalidOperationException("La vivienda referencia un hogar inexistente."));
            if (expected != dwelling.Occupancy) throw new InvalidOperationException("La ocupación de la vivienda no coincide con los integrantes de sus hogares.");
        }
        if (_householdDwelling.Count != _dwellings.Sum(d => d.HouseholdIds.Count)) throw new InvalidOperationException("El guardado contiene relaciones de vivienda incompletas.");
    }
}

public sealed record HousingManagerSnapshot(IReadOnlyList<DwellingSnapshot> Dwellings, IReadOnlyDictionary<Guid, Guid> HouseholdDwelling);
public sealed record DwellingSnapshot(Guid Id, string Name, string NeighborhoodName, DwellingTenure Tenure, int Capacity, int Occupancy, IReadOnlyList<Guid> HouseholdIds);
