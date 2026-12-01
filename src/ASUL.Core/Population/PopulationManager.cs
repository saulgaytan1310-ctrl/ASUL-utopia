namespace ASUL.Core.Population;

public sealed class PopulationManager
{
    private readonly List<Citizen> _citizens = [];
    public IReadOnlyList<Citizen> Citizens => _citizens.AsReadOnly();
    public int TotalPopulation => _citizens.Count;
    public double AverageAge => _citizens.Count == 0 ? 0d : _citizens.Average(c => c.Age);
    public double AverageHealth => _citizens.Count == 0 ? 0d : _citizens.Average(c => c.Health);
    public double AverageHappiness => _citizens.Count == 0 ? 0d : _citizens.Average(c => c.Happiness);

    public void AddCitizen(Citizen citizen)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        if (_citizens.Any(c => c.Id == citizen.Id))
            throw new InvalidOperationException("El ciudadano ya pertenece a esta población.");
        _citizens.Add(citizen);
    }

    public bool RemoveCitizen(Guid citizenId)
    {
        Citizen? citizen = FindCitizen(citizenId);
        return citizen is not null && _citizens.Remove(citizen);
    }

    public Citizen? FindCitizen(Guid citizenId) => _citizens.FirstOrDefault(c => c.Id == citizenId);
}
