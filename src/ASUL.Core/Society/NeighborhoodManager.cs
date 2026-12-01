using ASUL.Core.Population;

namespace ASUL.Core.Society;

public sealed class NeighborhoodManager
{
    private readonly List<Neighborhood> _neighborhoods = [];
    public IReadOnlyList<Neighborhood> Neighborhoods => _neighborhoods.AsReadOnly();
    public int TotalNeighborhoods => _neighborhoods.Count;
    public int TotalPopulation => _neighborhoods.Sum(n => n.Population);

    public void AddNeighborhood(Neighborhood neighborhood)
    {
        ArgumentNullException.ThrowIfNull(neighborhood);
        if (_neighborhoods.Any(n => n.Id == neighborhood.Id))
            throw new InvalidOperationException("El barrio ya está registrado.");
        if (_neighborhoods.Any(n => string.Equals(n.Name, neighborhood.Name, StringComparison.OrdinalIgnoreCase)))
            throw new InvalidOperationException("Ya existe un barrio con ese nombre.");
        _neighborhoods.Add(neighborhood);
    }

    public void AssignCitizen(Guid neighborhoodId, Citizen citizen)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        Neighborhood neighborhood = FindNeighborhood(neighborhoodId)
            ?? throw new KeyNotFoundException("No existe el barrio indicado.");
        if (FindNeighborhoodForCitizen(citizen.Id) is not null)
            throw new InvalidOperationException("El ciudadano ya está asignado a un barrio.");
        neighborhood.AddCitizen(citizen);
    }

    public bool RemoveCitizen(Guid citizenId)
    {
        Neighborhood? neighborhood = FindNeighborhoodForCitizen(citizenId);
        return neighborhood is not null && neighborhood.RemoveCitizen(citizenId);
    }

    public Neighborhood? FindNeighborhood(Guid id) => _neighborhoods.FirstOrDefault(n => n.Id == id);

    public Neighborhood? FindNeighborhoodForCitizen(Guid citizenId) =>
        _neighborhoods.FirstOrDefault(n => n.Citizens.Any(c => c.Id == citizenId));
}
