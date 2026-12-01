using ASUL.Core.Population;

namespace ASUL.Core.Households;

public sealed class HouseholdManager
{
    private readonly List<Household> _households = [];
    public IReadOnlyList<Household> Households => _households.AsReadOnly();
    public int TotalHouseholds => _households.Count;
    public int AssignedResidents => _households.Sum(h => h.MemberCount);

    public Household Create(string name, Guid? id = null)
    {
        var household = new Household(name, id);
        if (_households.Any(h => h.Id == household.Id)) throw new InvalidOperationException("El hogar ya está registrado.");
        if (_households.Any(h => string.Equals(h.Name, household.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Ya existe un hogar con ese nombre.");
        _households.Add(household);
        return household;
    }

    public bool AddResident(Guid householdId, Citizen citizen, PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        ArgumentNullException.ThrowIfNull(population);
        if (population.FindCitizen(citizen.Id) is null) throw new InvalidOperationException("Solo puede integrarse a un hogar una persona registrada en la población.");
        if (FindHouseholdForResident(citizen.Id) is not null) throw new InvalidOperationException("El residente ya pertenece a otro hogar.");
        Household household = Find(householdId) ?? throw new KeyNotFoundException("No se encontró el hogar.");
        return household.AddMember(citizen.Id);
    }

    public bool RemoveResident(Guid citizenId)
    {
        Household? household = FindHouseholdForResident(citizenId);
        return household is not null && household.RemoveMember(citizenId);
    }

    public bool RemoveHousehold(Guid householdId)
    {
        Household? household = Find(householdId);
        if (household is null) return false;
        _households.Remove(household);
        return true;
    }

    public Household? Find(Guid id) => _households.FirstOrDefault(h => h.Id == id);
    public Household? FindHouseholdForResident(Guid citizenId) => _households.FirstOrDefault(h => h.Members.Contains(citizenId));

    public HouseholdManagerSnapshot CreateSnapshot() => new(_households.Select(h =>
        new HouseholdSnapshot(h.Id, h.Name, h.Members.Order().ToArray())).ToArray());

    public void Restore(HouseholdManagerSnapshot snapshot, PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(population);
        _households.Clear();
        var assigned = new HashSet<Guid>();
        foreach (HouseholdSnapshot item in snapshot.Households)
        {
            Household household = Create(item.Name, item.Id);
            household.RestoreMembers(item.MemberIds);
            foreach (Guid memberId in item.MemberIds)
            {
                if (!assigned.Add(memberId) || population.FindCitizen(memberId) is null)
                    throw new InvalidOperationException("El guardado contiene integrantes de hogar inexistentes o asignados más de una vez.");
            }
        }
    }
}

public sealed record HouseholdManagerSnapshot(IReadOnlyList<HouseholdSnapshot> Households);
public sealed record HouseholdSnapshot(Guid Id, string Name, IReadOnlyList<Guid> MemberIds);
