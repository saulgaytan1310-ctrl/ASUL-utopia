using ASUL.Core.Constitution;

namespace ASUL.Core.Institutions;

public enum ConstitutionalCaseStatus { AwaitingPanel, AwaitingRuling, Constitutional, Unconstitutional, Closed }
public enum JurisdictionLevel { NeighborhoodAssembly, Congress, ExecutiveCouncil, Other }
public sealed record ConstitutionalChallenge(Guid Id, string LawReference, string ChallengedMeasure,
    IReadOnlyList<FundamentalRight> AffectedRights, bool ContentNeutral, bool ConcretePublicHarmEvidence,
    bool LessRestrictiveAlternativesConsidered, IReadOnlyList<Guid> JudgeIds, ConstitutionalCaseStatus Status,
    bool? FinalDecisionConstitutional, string? Rationale, int SubmittedMonth, int? RulingMonth);
public sealed record JurisdictionDispute(Guid Id, string Matter, JurisdictionLevel ClaimantA,
    JurisdictionLevel ClaimantB, IReadOnlyList<Guid> JudgeIds, JurisdictionLevel? CompetentAuthority,
    string? Rationale, int SubmittedMonth, int? DecisionMonth);
public sealed record ConstitutionalCourtSnapshot(IReadOnlyList<ConstitutionalChallenge> Challenges,
    IReadOnlyList<JurisdictionDispute> JurisdictionDisputes);

/// <summary>Constitutional review and jurisdiction resolution by randomly assigned career judges, not by a popular vote.</summary>
public sealed class ConstitutionalCourtManager
{
    private readonly List<ConstitutionalChallenge> _challenges = [];
    private readonly List<JurisdictionDispute> _disputes = [];
    private readonly ASUL.Core.Constitution.Constitution _constitution = new();
    public IReadOnlyList<ConstitutionalChallenge> Challenges => _challenges.AsReadOnly();
    public IReadOnlyList<JurisdictionDispute> JurisdictionDisputes => _disputes.AsReadOnly();

    public ConstitutionalChallenge SubmitChallenge(string lawReference, string challengedMeasure,
        IEnumerable<FundamentalRight> affectedRights, bool contentNeutral, bool concretePublicHarmEvidence,
        bool lessRestrictiveAlternativesConsidered, int month)
    {
        ArgumentNullException.ThrowIfNull(affectedRights);
        FundamentalRight[] rights = affectedRights.Distinct().ToArray();
        if (string.IsNullOrWhiteSpace(lawReference) || string.IsNullOrWhiteSpace(challengedMeasure) || month < 0 ||
            rights.Any(r => !Enum.IsDefined(r)))
            throw new ArgumentException("La impugnación requiere referencia legal, medida y derechos identificados.");
        var item = new ConstitutionalChallenge(Guid.NewGuid(), lawReference.Trim(), challengedMeasure.Trim(), rights,
            contentNeutral, concretePublicHarmEvidence, lessRestrictiveAlternativesConsidered, [],
            ConstitutionalCaseStatus.AwaitingPanel, null, null, month, null);
        _challenges.Add(item);
        return item;
    }

    public ConstitutionalChallenge AssignPanel(Guid challengeId, IEnumerable<Guid> careerJudgeIds, Random random)
    {
        ArgumentNullException.ThrowIfNull(careerJudgeIds); ArgumentNullException.ThrowIfNull(random);
        int index = FindChallenge(challengeId);
        ConstitutionalChallenge item = _challenges[index];
        if (item.Status != ConstitutionalCaseStatus.AwaitingPanel) throw new InvalidOperationException("La impugnación ya tiene un tribunal asignado.");
        Guid[] pool = careerJudgeIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (pool.Length < 3) throw new InvalidOperationException("Se necesitan tres jueces de carrera elegibles.");
        Guid[] panel = pool.OrderBy(_ => random.Next()).Take(3).ToArray();
        _challenges[index] = item with { JudgeIds = panel, Status = ConstitutionalCaseStatus.AwaitingRuling };
        return _challenges[index];
    }

    public ConstitutionalChallenge Rule(Guid challengeId, IReadOnlyDictionary<Guid, bool> panelVotes,
        string rationale, int month)
    {
        ArgumentNullException.ThrowIfNull(panelVotes);
        int index = FindChallenge(challengeId);
        ConstitutionalChallenge item = _challenges[index];
        if (item.Status != ConstitutionalCaseStatus.AwaitingRuling || item.JudgeIds.Count != 3)
            throw new InvalidOperationException("No hay un tribunal constitucional asignado.");
        if (panelVotes.Count != 3 || panelVotes.Keys.Any(id => !item.JudgeIds.Contains(id)) || string.IsNullOrWhiteSpace(rationale) || month < item.SubmittedMonth)
            throw new ArgumentException("La resolución requiere el voto de los tres jueces, motivación y fecha válida.");
        bool hasProtectedRestriction = item.AffectedRights.Any(_constitution.Protects);
        // A restriction is narrowly justifiable only when it is content-neutral, tied to concrete harm,
        // and less restrictive alternatives were considered. Majority preference alone is never enough.
        bool rightsJustification = !hasProtectedRestriction ||
            (item.ContentNeutral && item.ConcretePublicHarmEvidence && item.LessRestrictiveAlternativesConsidered);
        bool panelMajorityUpholds = panelVotes.Values.Count(v => v) >= 2;
        bool constitutional = rightsJustification && panelMajorityUpholds;
        _challenges[index] = item with { Status = constitutional ? ConstitutionalCaseStatus.Constitutional : ConstitutionalCaseStatus.Unconstitutional,
            FinalDecisionConstitutional = constitutional, Rationale = rationale.Trim(), RulingMonth = month };
        return _challenges[index];
    }

    public JurisdictionDispute SubmitJurisdictionDispute(string matter, JurisdictionLevel claimantA,
        JurisdictionLevel claimantB, int month)
    {
        if (string.IsNullOrWhiteSpace(matter) || !Enum.IsDefined(claimantA) || !Enum.IsDefined(claimantB) ||
            claimantA == claimantB || month < 0)
            throw new ArgumentException("El conflicto debe identificar dos autoridades distintas y el asunto disputado.");
        var dispute = new JurisdictionDispute(Guid.NewGuid(), matter.Trim(), claimantA, claimantB, [], null, null, month, null);
        _disputes.Add(dispute);
        return dispute;
    }

    public JurisdictionDispute ResolveJurisdiction(Guid disputeId, IEnumerable<Guid> careerJudgeIds,
        IEnumerable<Guid> panelVotesForA, string rationale, int month, Random random)
    {
        ArgumentNullException.ThrowIfNull(careerJudgeIds); ArgumentNullException.ThrowIfNull(panelVotesForA); ArgumentNullException.ThrowIfNull(random);
        int index = _disputes.FindIndex(d => d.Id == disputeId);
        if (index < 0) throw new KeyNotFoundException("No se encontró el conflicto de competencia.");
        JurisdictionDispute dispute = _disputes[index];
        if (dispute.CompetentAuthority.HasValue) throw new InvalidOperationException("El conflicto ya fue resuelto.");
        Guid[] eligible = careerJudgeIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (eligible.Length < 3) throw new InvalidOperationException("Se necesitan tres jueces de carrera.");
        Guid[] panel = eligible.OrderBy(_ => random.Next()).Take(3).ToArray();
        Guid[] votesA = panelVotesForA.Distinct().ToArray();
        if (votesA.Any(id => !panel.Contains(id)) || string.IsNullOrWhiteSpace(rationale) || month < dispute.SubmittedMonth)
            throw new ArgumentException("El voto del tribunal o su motivación no son válidos.");
        JurisdictionLevel authority = votesA.Length >= 2 ? dispute.ClaimantA : dispute.ClaimantB;
        _disputes[index] = dispute with { JudgeIds = panel, CompetentAuthority = authority, Rationale = rationale.Trim(), DecisionMonth = month };
        return _disputes[index];
    }

    private int FindChallenge(Guid id)
    {
        int index = _challenges.FindIndex(c => c.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException("No se encontró la impugnación constitucional.");
    }

    public ConstitutionalCourtSnapshot CreateSnapshot() => new(_challenges.ToArray(), _disputes.ToArray());
    public void Restore(ConstitutionalCourtSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Challenges.Any(c => c.Id == Guid.Empty || c.SubmittedMonth < 0 || c.AffectedRights.Any(r => !Enum.IsDefined(r)) ||
                (c.Status == ConstitutionalCaseStatus.AwaitingRuling && c.JudgeIds.Count != 3) || c.JudgeIds.Distinct().Count() != c.JudgeIds.Count ||
                c.RulingMonth.HasValue != c.FinalDecisionConstitutional.HasValue ||
                (c.RulingMonth.HasValue && (c.RulingMonth < c.SubmittedMonth || c.Status is not (ConstitutionalCaseStatus.Constitutional or ConstitutionalCaseStatus.Unconstitutional)))) ||
            snapshot.JurisdictionDisputes.Any(d => d.Id == Guid.Empty || d.SubmittedMonth < 0 || d.ClaimantA == d.ClaimantB ||
                d.JudgeIds.Distinct().Count() != d.JudgeIds.Count || d.CompetentAuthority.HasValue != d.DecisionMonth.HasValue ||
                (d.CompetentAuthority.HasValue && (d.DecisionMonth < d.SubmittedMonth || d.JudgeIds.Count != 3))))
            throw new InvalidOperationException("El registro del tribunal constitucional contiene datos inválidos.");
        _challenges.Clear(); _disputes.Clear(); _challenges.AddRange(snapshot.Challenges); _disputes.AddRange(snapshot.JurisdictionDisputes);
    }
}
