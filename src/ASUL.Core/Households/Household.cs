namespace ASUL.Core.Households;

/// <summary>A voluntary group of co-residents. Membership never implies kinship.</summary>
public sealed class Household
{
    private readonly HashSet<Guid> _members = [];
    public Guid Id { get; }
    public string Name { get; private set; }
    public IReadOnlySet<Guid> Members => _members.ToHashSet();
    public int MemberCount => _members.Count;

    public Household(string name, Guid? id = null)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("El hogar necesita un nombre.", nameof(name));
        Id = id ?? Guid.NewGuid();
        if (Id == Guid.Empty) throw new ArgumentException("El identificador del hogar no puede estar vacío.", nameof(id));
        Name = name.Trim();
    }

    public void Rename(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) throw new ArgumentException("El nombre es obligatorio.", nameof(name));
        Name = name.Trim();
    }

    internal bool AddMember(Guid citizenId)
    {
        if (citizenId == Guid.Empty) throw new ArgumentException("El ciudadano no puede tener un identificador vacío.", nameof(citizenId));
        return _members.Add(citizenId);
    }

    internal bool RemoveMember(Guid citizenId) => _members.Remove(citizenId);
    internal void RestoreMembers(IEnumerable<Guid> ids)
    {
        ArgumentNullException.ThrowIfNull(ids);
        foreach (Guid id in ids)
            if (id == Guid.Empty || !_members.Add(id)) throw new InvalidOperationException("La lista de integrantes del hogar contiene identificadores inválidos o repetidos.");
    }
}
