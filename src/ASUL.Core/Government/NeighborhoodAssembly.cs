namespace ASUL.Core.Government;

/// <summary>One neighborhood's resident assembly. Each registered resident may vote once.</summary>
public sealed class NeighborhoodAssembly
{
    private readonly HashSet<Guid> _members;
    private readonly Dictionary<Guid, bool?> _votes = [];
    private readonly HashSet<Guid> _voted = [];

    public Guid NeighborhoodId { get; }
    public int MemberCount => _members.Count;

    public NeighborhoodAssembly(Guid neighborhoodId, IEnumerable<Guid> memberIds)
    {
        if (neighborhoodId == Guid.Empty)
            throw new ArgumentException("El barrio debe tener un identificador válido.", nameof(neighborhoodId));
        ArgumentNullException.ThrowIfNull(memberIds);
        NeighborhoodId = neighborhoodId;
        _members = memberIds.Where(id => id != Guid.Empty).ToHashSet();
        foreach (Guid memberId in _members)
            _votes.Add(memberId, null);
    }

    public void CastVote(Guid citizenId, bool? vote)
    {
        if (!_members.Contains(citizenId))
            throw new InvalidOperationException("Solo los residentes registrados pueden votar en esta asamblea.");
        if (!_voted.Add(citizenId))
            throw new InvalidOperationException("Cada residente puede emitir un voto una sola vez.");
        _votes[citizenId] = vote;
    }

    public AssemblyVoteResult GetResult()
    {
        int yes = _votes.Values.Count(v => v == true);
        int no = _votes.Values.Count(v => v == false);
        int abstentions = _voted.Count(id => _votes[id] is null);
        return new AssemblyVoteResult(yes, no, abstentions);
    }
}
