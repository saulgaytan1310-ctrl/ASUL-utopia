using ASUL.Core.Population;

namespace ASUL.Core.Society;

public sealed class Neighborhood
{
    private readonly List<Citizen> _citizens = [];
    public Guid Id { get; }
    public string Name { get; }
    public IReadOnlyList<Citizen> Citizens => _citizens.AsReadOnly();
    public int Population => _citizens.Count;

    public Neighborhood(string name) : this(Guid.NewGuid(), name) { }

    public Neighborhood(Guid id, string name)
    {
        if (id == Guid.Empty)
            throw new ArgumentException("El identificador no puede estar vacío.", nameof(id));
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("El nombre del barrio es obligatorio.", nameof(name));
        Id = id;
        Name = name.Trim();
    }

    internal void AddCitizen(Citizen citizen)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        if (_citizens.Any(c => c.Id == citizen.Id))
            throw new InvalidOperationException("El ciudadano ya pertenece a este barrio.");
        _citizens.Add(citizen);
    }

    internal bool RemoveCitizen(Guid citizenId)
    {
        Citizen? citizen = _citizens.FirstOrDefault(c => c.Id == citizenId);
        return citizen is not null && _citizens.Remove(citizen);
    }
}
