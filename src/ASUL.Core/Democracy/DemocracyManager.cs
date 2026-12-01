using ASUL.Core.Society;

namespace ASUL.Core.Democracy;

public enum DemocraticBody { NeighborhoodAssembly, Congress, ExecutiveCouncil, CitizensAuditOffice, CitywideConsultation }
public enum BillStatus { Draft, PassedCongress, SuspendedForConsultation, ApprovedByConsultation, Rejected, InForce }

public sealed record Mandate(Guid CitizenId, string Office, string Constituency, int StartMonth, int EndMonth, bool ReElectionAuthorized = false)
{
    public bool IsActiveAt(int month) => month >= StartMonth && month < EndMonth;
}

public sealed record ElectionResult(Guid ConstituencyId, Guid WinnerId, int VotesReceived, int ValidVotes, int Abstentions, int Month);
public sealed record NeighborhoodElectionSession(Guid Id, Guid NeighborhoodId, IReadOnlyList<Guid> CandidateIds,
    IReadOnlyList<Guid> EligibleVoterIds, IReadOnlyDictionary<Guid, Guid?> Ballots, int OpeningMonth,
    bool ReElectionAuthorized, bool IsClosed);
public sealed record ExecutiveCouncilMember(Guid CitizenId, int StartMonth, int EndMonth);
public sealed record ComptrollerMember(Guid CitizenId, int StartMonth, int EndMonth);
public sealed record OversightBill(Guid Id, string Title, string Description, BillStatus Status, int SubmittedMonth, int? CongressVoteMonth, IReadOnlyDictionary<Guid, AssemblyVoteSummary> AssemblyVotes)
{
    public int RequiredNeighborhoodCount { get; init; }
}
public sealed record AssemblyVoteSummary(int Yes, int No, int Abstentions)
{
    public int Total => Yes + No + Abstentions;
    public bool Approved => Total > 0 && Yes > No;
}
public sealed record DemocracyManagerSnapshot(
    IReadOnlyList<Mandate> Mandates,
    IReadOnlyList<ExecutiveCouncilMember> ExecutiveCouncil,
    IReadOnlyList<ComptrollerMember> Comptrollership,
    IReadOnlyList<OversightBill> Bills,
    IReadOnlyList<ElectionResult> ElectionHistory,
    IReadOnlyList<NeighborhoodElectionSession> ElectionSessions);

/// <summary>Implements Asul's representative mandates and participatory legislative safeguards.</summary>
public sealed class DemocracyManager
{
    private readonly List<Mandate> _mandates = [];
    private readonly List<ExecutiveCouncilMember> _executive = [];
    private readonly List<ComptrollerMember> _comptrollers = [];
    private readonly List<OversightBill> _bills = [];
    private readonly List<ElectionResult> _elections = [];
    private readonly List<NeighborhoodElectionSession> _electionSessions = [];

    public IReadOnlyList<Mandate> Mandates => _mandates.AsReadOnly();
    public IReadOnlyList<ExecutiveCouncilMember> ExecutiveCouncil => _executive.AsReadOnly();
    public IReadOnlyList<ComptrollerMember> Comptrollership => _comptrollers.AsReadOnly();
    public IReadOnlyList<OversightBill> Bills => _bills.AsReadOnly();
    public IReadOnlyList<ElectionResult> ElectionHistory => _elections.AsReadOnly();
    public IReadOnlyList<NeighborhoodElectionSession> ElectionSessions => _electionSessions.AsReadOnly();
    public IReadOnlyList<Mandate> ActiveCongressMembers(int month) => _mandates.Where(m => m.Office == "Congresista" && m.IsActiveAt(month)).ToArray();

    public NeighborhoodElectionSession OpenNeighborhoodElection(Neighborhood neighborhood, IEnumerable<Guid> candidateIds,
        int currentMonth, bool reElectionAuthorized = false)
    {
        ArgumentNullException.ThrowIfNull(neighborhood); ArgumentNullException.ThrowIfNull(candidateIds);
        Guid[] candidates = candidateIds.Distinct().ToArray();
        if (currentMonth < 0 || candidates.Length == 0 || candidates.Any(id => !neighborhood.Citizens.Any(c => c.Id == id)))
            throw new InvalidOperationException("La elección necesita candidaturas residentes del barrio.");
        if (_electionSessions.Any(e => e.NeighborhoodId == neighborhood.Id && !e.IsClosed))
            throw new InvalidOperationException("Ya existe una elección abierta en este barrio.");
        var session = new NeighborhoodElectionSession(Guid.NewGuid(), neighborhood.Id, candidates,
            neighborhood.Citizens.Select(c => c.Id).ToArray(), new Dictionary<Guid, Guid?>(), currentMonth, reElectionAuthorized, false);
        _electionSessions.Add(session); return session;
    }

    public NeighborhoodElectionSession CastNeighborhoodBallot(Guid sessionId, Guid voterId, Guid? candidateId)
    {
        int index = _electionSessions.FindIndex(e => e.Id == sessionId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la elección.");
        NeighborhoodElectionSession session = _electionSessions[index];
        if (session.IsClosed) throw new InvalidOperationException("La elección ya fue cerrada.");
        if (!session.EligibleVoterIds.Contains(voterId)) throw new InvalidOperationException("La persona no puede votar en este barrio.");
        if (candidateId.HasValue && !session.CandidateIds.Contains(candidateId.Value)) throw new InvalidOperationException("La candidatura no pertenece a esta elección.");
        if (session.Ballots.ContainsKey(voterId)) throw new InvalidOperationException("Cada residente puede emitir un voto una sola vez.");
        var ballots = session.Ballots.ToDictionary(x => x.Key, x => x.Value);
        ballots.Add(voterId, candidateId);
        _electionSessions[index] = session with { Ballots = ballots };
        return _electionSessions[index];
    }

    public ElectionResult CloseNeighborhoodElection(Guid sessionId)
    {
        int index = _electionSessions.FindIndex(e => e.Id == sessionId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la elección.");
        NeighborhoodElectionSession session = _electionSessions[index];
        if (session.IsClosed) throw new InvalidOperationException("La elección ya fue cerrada.");
        if (!session.Ballots.Values.Any(v => v.HasValue)) throw new InvalidOperationException("No hay votos válidos para proclamar un resultado.");
        // All ballots are generated through CastNeighborhoodBallot, which enforces one vote per resident.
        var tallies = session.CandidateIds.ToDictionary(id => id, id => session.Ballots.Values.Count(v => v == id));
        Guid winner = tallies.OrderByDescending(p => p.Value).ThenBy(p => p.Key).First().Key;
        int valid = session.Ballots.Values.Count(v => v.HasValue);
        int abstentions = session.Ballots.Count - valid;
        var prior = _mandates.LastOrDefault(m => m.Office == "Representante vecinal" && m.Constituency == session.NeighborhoodId.ToString("D") && m.CitizenId == winner);
        if (prior is not null && !session.ReElectionAuthorized) throw new InvalidOperationException("La reelección requiere autorización expresa de la asamblea.");
        for (int i = 0; i < _mandates.Count; i++)
            if (_mandates[i].Office == "Representante vecinal" && _mandates[i].Constituency == session.NeighborhoodId.ToString("D") && _mandates[i].IsActiveAt(session.OpeningMonth))
                _mandates[i] = _mandates[i] with { EndMonth = session.OpeningMonth };
        _mandates.Add(new Mandate(winner, "Representante vecinal", session.NeighborhoodId.ToString("D"), session.OpeningMonth, checked(session.OpeningMonth + 24), session.ReElectionAuthorized));
        var result = new ElectionResult(session.NeighborhoodId, winner, tallies[winner], valid, abstentions, session.OpeningMonth);
        _elections.Add(result);
        _electionSessions[index] = session with { IsClosed = true };
        return result;
    }

    public ElectionResult ElectNeighborhoodRepresentative(
        Neighborhood neighborhood,
        IEnumerable<Guid> candidateIds,
        IReadOnlyDictionary<Guid, Guid?> ballots,
        int currentMonth,
        bool reElectionAuthorized = false)
    {
        ArgumentNullException.ThrowIfNull(neighborhood);
        ArgumentNullException.ThrowIfNull(candidateIds);
        ArgumentNullException.ThrowIfNull(ballots);
        if (currentMonth < 0) throw new ArgumentOutOfRangeException(nameof(currentMonth));
        Guid[] candidates = candidateIds.Distinct().ToArray();
        if (candidates.Length == 0 || candidates.Any(id => !neighborhood.Citizens.Any(c => c.Id == id)))
            throw new InvalidOperationException("Las candidaturas deben pertenecer al barrio.");
        ValidateBallots(neighborhood, candidates, ballots);
        var tallies = candidates.ToDictionary(id => id, id => ballots.Values.Count(v => v == id));
        Guid winner = tallies.OrderByDescending(pair => pair.Value).ThenBy(pair => pair.Key).First().Key;
        int valid = ballots.Values.Count(id => id.HasValue);
        if (valid == 0) throw new InvalidOperationException("La elección no puede proclamarse sin votos válidos.");
        int abstentions = ballots.Count - valid;
        var prior = _mandates.LastOrDefault(m => m.Office == "Representante vecinal" && m.Constituency == neighborhood.Id.ToString("D") && m.CitizenId == winner);
        if (prior is not null && !reElectionAuthorized)
            throw new InvalidOperationException("La reelección requiere autorización expresa de la asamblea.");
        for (int i = 0; i < _mandates.Count; i++)
            if (_mandates[i].Office == "Representante vecinal" && _mandates[i].Constituency == neighborhood.Id.ToString("D") && _mandates[i].IsActiveAt(currentMonth))
                _mandates[i] = _mandates[i] with { EndMonth = currentMonth };
        _mandates.Add(new Mandate(winner, "Representante vecinal", neighborhood.Id.ToString("D"), currentMonth, checked(currentMonth + 24), reElectionAuthorized));
        var result = new ElectionResult(neighborhood.Id, winner, tallies[winner], valid, abstentions, currentMonth);
        _elections.Add(result);
        return result;
    }

    public void RevokeNeighborhoodRepresentative(Guid neighborhoodId, Guid representativeId, int currentMonth, int votesForRecall, int votesAgainstRecall)
    {
        if (neighborhoodId == Guid.Empty || representativeId == Guid.Empty) throw new ArgumentException("Los identificadores son obligatorios.");
        if (votesForRecall < 0 || votesAgainstRecall < 0 || votesForRecall + votesAgainstRecall == 0)
            throw new ArgumentOutOfRangeException(nameof(votesForRecall));
        Mandate mandate = _mandates.FirstOrDefault(m => m.Office == "Representante vecinal" && m.Constituency == neighborhoodId.ToString("D") && m.CitizenId == representativeId && m.IsActiveAt(currentMonth))
            ?? throw new InvalidOperationException("No existe un mandato vecinal activo para esa persona.");
        if (votesForRecall <= votesAgainstRecall) throw new InvalidOperationException("La revocación no alcanzó la mayoría de votos.");
        int mandateIndex = _mandates.IndexOf(mandate);
        _mandates[mandateIndex] = mandate with { EndMonth = currentMonth };
    }

    public IReadOnlyList<Mandate> FormCongress(int currentMonth, IReadOnlyDictionary<Guid, Guid?> ballots, bool communityAllowsReelection = false)
    {
        if (currentMonth < 0) throw new ArgumentOutOfRangeException(nameof(currentMonth));
        ArgumentNullException.ThrowIfNull(ballots);
        Mandate[] representatives = _mandates.Where(m => m.Office == "Representante vecinal" && m.IsActiveAt(currentMonth)).ToArray();
        if (representatives.Length == 0) throw new InvalidOperationException("No existen representantes vecinales con mandato activo.");
        HashSet<Guid> eligible = representatives.Select(m => m.CitizenId).ToHashSet();
        if (ballots.Keys.Any(id => !eligible.Contains(id)) || ballots.Count != representatives.Length ||
            eligible.Any(id => !ballots.ContainsKey(id)) ||
            ballots.Values.Where(id => id.HasValue).Any(id => !representatives.Any(m => m.CitizenId == id!.Value)))
            throw new InvalidOperationException("Cada representante vigente debe emitir un voto o abstenerse, y solo pueden elegirse representantes del padrón.");
        var tallies = eligible.ToDictionary(id => id, id => ballots.Values.Count(v => v == id));
        if (!ballots.Values.Any(v => v.HasValue))
            throw new InvalidOperationException("El Congreso requiere al menos un voto válido de sus representantes.");
        // The source document does not define the chamber size or electoral formula. In this model,
        // representatives vote among themselves and any candidate receiving at least one vote is elected.
        Guid[] elected = tallies.Where(x => x.Value > 0).OrderByDescending(x => x.Value).ThenBy(x => x.Key).Select(x => x.Key).ToArray();
        Guid[] eligibleAfterReelectionRule = elected.Where(person => communityAllowsReelection ||
            !_mandates.Any(m => m.Office == "Congresista" && m.CitizenId == person)).ToArray();
        if (eligibleAfterReelectionRule.Length == 0)
            throw new InvalidOperationException("No quedó ninguna candidatura elegible para integrar el Congreso. Se requiere autorización comunitaria para reelegir o nuevas candidaturas.");
        for (int i = 0; i < _mandates.Count; i++)
            if (_mandates[i].Office == "Congresista" && _mandates[i].IsActiveAt(currentMonth))
                _mandates[i] = _mandates[i] with { EndMonth = currentMonth };
        var current = new List<Mandate>();
        foreach (Guid person in eligibleAfterReelectionRule)
        {
            Mandate mandate = new(person, "Congresista", "Ciudad", currentMonth, checked(currentMonth + 24), communityAllowsReelection);
            _mandates.Add(mandate); current.Add(mandate);
        }
        return current.AsReadOnly();
    }

    public IReadOnlyList<ExecutiveCouncilMember> ElectExecutiveCouncil(int currentMonth,
        IReadOnlyDictionary<Guid, IReadOnlyList<Guid>> congressionalBallots)
    {
        ArgumentNullException.ThrowIfNull(congressionalBallots);
        if (currentMonth < 0) throw new ArgumentOutOfRangeException(nameof(currentMonth));
        Guid[] congress = ActiveCongressMembers(currentMonth).Select(m => m.CitizenId).Distinct().ToArray();
        if (congress.Length == 0 || congressionalBallots.Count != congress.Length ||
            congressionalBallots.Keys.Any(id => !congress.Contains(id)) || congress.Any(id => !congressionalBallots.ContainsKey(id)))
            throw new InvalidOperationException("Cada integrante del Congreso vigente debe registrar una papeleta o abstenerse para elegir al Consejo Ejecutivo.");

        foreach (var ballot in congressionalBallots)
        {
            if (ballot.Value is null) throw new InvalidOperationException("Una papeleta del Consejo Ejecutivo no puede ser nula.");
            Guid[] choices = ballot.Value.ToArray();
            if (choices.Length != 0 && (choices.Length != 5 || choices.Any(id => id == Guid.Empty) || choices.Distinct().Count() != 5))
                throw new InvalidOperationException("Cada congresista debe seleccionar cinco candidaturas distintas o abstenerse.");
        }

        Guid[] candidates = congressionalBallots.Values.SelectMany(v => v).Distinct().ToArray();
        if (candidates.Length < 5)
            throw new InvalidOperationException("Se requieren al menos cinco candidaturas residentes para elegir al Consejo Ejecutivo.");
        var tallies = candidates.ToDictionary(id => id, id => congressionalBallots.Values.Sum(v => v.Count(candidate => candidate == id)));
        Guid[] winners = tallies.OrderByDescending(x => x.Value).ThenBy(x => x.Key).Take(5).Select(x => x.Key).ToArray();
        if (winners.Length != 5) throw new InvalidOperationException("No se pudieron elegir cinco integrantes.");
        for (int i = 0; i < _executive.Count; i++)
            if (_executive[i].EndMonth > currentMonth)
                _executive[i] = _executive[i] with { EndMonth = currentMonth };
        _executive.AddRange(winners.Select(id => new ExecutiveCouncilMember(id, currentMonth, checked(currentMonth + 24))));
        return _executive.AsReadOnly();
    }

    public IReadOnlyList<ComptrollerMember> DrawComptrollership(IEnumerable<Guid> volunteerIds, int currentMonth, Random random)
    {
        ArgumentNullException.ThrowIfNull(volunteerIds); ArgumentNullException.ThrowIfNull(random);
        if (currentMonth < 0) throw new ArgumentOutOfRangeException(nameof(currentMonth));
        Guid[] volunteers = volunteerIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        ComptrollerMember[] active = _comptrollers.Where(member => member.EndMonth > currentMonth).ToArray();
        if (active.Length > 7) throw new InvalidOperationException("La Contraloría excede sus siete integrantes.");
        int vacancies = 7 - active.Length;
        if (vacancies == 0) return active;
        // A former comptroller cannot be drawn again: expired mandates stay in the audit history.
        HashSet<Guid> previouslyServed = _comptrollers.Select(m => m.CitizenId).ToHashSet();
        Guid[] eligible = volunteers.Where(id => !previouslyServed.Contains(id)).ToArray();
        if (eligible.Length < vacancies) throw new InvalidOperationException("No hay suficientes personas voluntarias para cubrir las vacantes de la Contraloría.");
        Guid[] selected = eligible.OrderBy(_ => random.Next()).Take(vacancies).ToArray();
        foreach (Guid id in selected)
            _comptrollers.Add(new ComptrollerMember(id, currentMonth, checked(currentMonth + 36)));
        return _comptrollers.AsReadOnly();
    }

    /// <summary>Stages the first seven mandates so roughly one third renews every year.</summary>
    public IReadOnlyList<ComptrollerMember> DrawInitialStaggeredComptrollership(IEnumerable<Guid> volunteerIds, int currentMonth, Random random)
    {
        ArgumentNullException.ThrowIfNull(volunteerIds); ArgumentNullException.ThrowIfNull(random);
        if (_comptrollers.Count != 0) throw new InvalidOperationException("La primera Contraloría ya fue sorteada.");
        Guid[] volunteers = volunteerIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (volunteers.Length < 7) throw new InvalidOperationException("Se necesitan al menos siete personas voluntarias.");
        Guid[] selected = volunteers.OrderBy(_ => random.Next()).Take(7).ToArray();
        for (int i = 0; i < selected.Length; i++)
        {
            int cohortEnd = i < 3 ? 12 : i < 5 ? 24 : 36;
            _comptrollers.Add(new ComptrollerMember(selected[i], currentMonth, checked(currentMonth + cohortEnd)));
        }
        return _comptrollers.AsReadOnly();
    }

    public OversightBill SubmitBill(string title, string description, int currentMonth)
    {
        if (string.IsNullOrWhiteSpace(title) || string.IsNullOrWhiteSpace(description)) throw new ArgumentException("La ley necesita título y descripción.");
        var bill = new OversightBill(Guid.NewGuid(), title.Trim(), description.Trim(), BillStatus.Draft, currentMonth, null, new Dictionary<Guid, AssemblyVoteSummary>());
        _bills.Add(bill); return bill;
    }

    public OversightBill RecordCongressVote(Guid billId, int currentMonth, int yes, int no, int abstentions)
    {
        OversightBill bill = FindBill(billId);
        ValidateVoteCounts(yes, no, abstentions);
        int expectedVotes = ActiveCongressMembers(currentMonth).Count;
        if (expectedVotes == 0 || yes + no + abstentions != expectedVotes)
            throw new InvalidOperationException("La votación debe incluir exactamente un voto o abstención por cada integrante del Congreso vigente.");
        if (bill.Status != BillStatus.Draft) throw new InvalidOperationException("La iniciativa ya fue votada.");
        BillStatus status = yes > no ? BillStatus.PassedCongress : BillStatus.Rejected;
        ReplaceBill(bill with { Status = status, CongressVoteMonth = currentMonth });
        return FindBill(billId);
    }

    public OversightBill RecordNeighborhoodVotes(Guid billId, IReadOnlyDictionary<Guid, AssemblyVoteSummary> votes)
    {
        ArgumentNullException.ThrowIfNull(votes);
        OversightBill bill = FindBill(billId);
        if (bill.Status != BillStatus.PassedCongress) throw new InvalidOperationException("Solo una ley aprobada por el Congreso puede someterse a revisión de barrios.");
        if (votes.Count == 0 || votes.Values.Any(v => v.Yes < 0 || v.No < 0 || v.Abstentions < 0)) throw new ArgumentException("Los resultados de las asambleas no son válidos.");
        int rejected = votes.Values.Count(v => !v.Approved);
        BillStatus status = rejected > votes.Count / 2 ? BillStatus.SuspendedForConsultation : BillStatus.InForce;
        ReplaceBill(bill with { Status = status, AssemblyVotes = votes.ToDictionary(x => x.Key, x => x.Value) });
        return FindBill(billId);
    }

    public OversightBill RecordNeighborhoodVote(Guid billId, Guid neighborhoodId, AssemblyVoteSummary vote, int totalNeighborhoods)
    {
        if (neighborhoodId == Guid.Empty || totalNeighborhoods < 1 || vote.Yes < 0 || vote.No < 0 || vote.Abstentions < 0 || vote.Total == 0)
            throw new ArgumentException("El voto de barrio no es válido.");
        OversightBill bill = FindBill(billId);
        if (bill.Status != BillStatus.PassedCongress) throw new InvalidOperationException("La ley no está pendiente de revisión vecinal.");
        if (bill.RequiredNeighborhoodCount != 0 && bill.RequiredNeighborhoodCount != totalNeighborhoods)
            throw new InvalidOperationException("El número de barrios no puede cambiar durante una revisión legislativa.");
        if (bill.AssemblyVotes.ContainsKey(neighborhoodId)) throw new InvalidOperationException("El barrio ya registró su voto.");
        var votes = bill.AssemblyVotes.ToDictionary(x => x.Key, x => x.Value);
        votes.Add(neighborhoodId, vote);
        BillStatus status = BillStatus.PassedCongress;
        if (votes.Count == totalNeighborhoods)
        {
            int rejected = votes.Values.Count(v => !v.Approved);
            status = rejected > totalNeighborhoods / 2 ? BillStatus.SuspendedForConsultation : BillStatus.InForce;
        }
        else if (votes.Count > totalNeighborhoods)
            throw new InvalidOperationException("Se recibieron más votos de barrio que barrios registrados.");
        ReplaceBill(bill with { AssemblyVotes = votes, RequiredNeighborhoodCount = totalNeighborhoods, Status = status });
        return FindBill(billId);
    }

    public OversightBill RecordCitywideConsultation(Guid billId, int yes, int no, int abstentions)
    {
        ValidateVoteCounts(yes, no, abstentions);
        OversightBill bill = FindBill(billId);
        if (bill.Status != BillStatus.SuspendedForConsultation) throw new InvalidOperationException("La ley no está pendiente de consulta ciudadana.");
        BillStatus status = yes > no ? BillStatus.ApprovedByConsultation : BillStatus.Rejected;
        ReplaceBill(bill with { Status = status }); return FindBill(billId);
    }

    private void ValidateBallots(Neighborhood neighborhood, Guid[] candidates, IReadOnlyDictionary<Guid, Guid?> ballots)
    {
        HashSet<Guid> residents = neighborhood.Citizens.Select(c => c.Id).ToHashSet();
        if (ballots.Keys.Any(id => !residents.Contains(id)) || ballots.Values.Where(v => v.HasValue).Any(v => !candidates.Contains(v!.Value)))
            throw new InvalidOperationException("La votación contiene personas o candidaturas ajenas al barrio.");
    }
    private static void ValidateVoteCounts(int yes, int no, int abstentions)
    {
        if (yes < 0 || no < 0 || abstentions < 0 || yes + no + abstentions == 0) throw new ArgumentOutOfRangeException(nameof(yes));
    }
    private OversightBill FindBill(Guid id) => _bills.FirstOrDefault(b => b.Id == id) ?? throw new KeyNotFoundException("No se encontró la iniciativa.");
    private void ReplaceBill(OversightBill replacement) { int index = _bills.FindIndex(b => b.Id == replacement.Id); _bills[index] = replacement; }

    public DemocracyManagerSnapshot CreateSnapshot() => new(_mandates.ToArray(), _executive.ToArray(), _comptrollers.ToArray(), _bills.ToArray(), _elections.ToArray(), _electionSessions.ToArray());
    public void Restore(DemocracyManagerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _mandates.Clear(); _executive.Clear(); _comptrollers.Clear(); _bills.Clear(); _elections.Clear(); _electionSessions.Clear();
        if (snapshot.Mandates.Any(m => m.CitizenId == Guid.Empty || m.StartMonth < 0 || m.EndMonth <= m.StartMonth) ||
            snapshot.ExecutiveCouncil.Any(m => m.CitizenId == Guid.Empty || m.StartMonth < 0 || m.EndMonth <= m.StartMonth) ||
            snapshot.Comptrollership.Any(m => m.CitizenId == Guid.Empty || m.StartMonth < 0 || m.EndMonth <= m.StartMonth) ||
            snapshot.Comptrollership.Select(m => m.CitizenId).Distinct().Count() != snapshot.Comptrollership.Count ||
            snapshot.Comptrollership.Any(m => snapshot.Comptrollership.Count(other => other.StartMonth <= m.StartMonth && other.EndMonth > m.StartMonth) > 7) ||
            snapshot.Bills.Any(b => b.RequiredNeighborhoodCount < 0 || b.AssemblyVotes.Count > b.RequiredNeighborhoodCount && b.RequiredNeighborhoodCount > 0) ||
            snapshot.ElectionSessions.Any(e => e.Id == Guid.Empty || e.NeighborhoodId == Guid.Empty || e.CandidateIds.Count == 0 ||
                e.CandidateIds.Distinct().Count() != e.CandidateIds.Count || e.EligibleVoterIds.Distinct().Count() != e.EligibleVoterIds.Count ||
                e.Ballots.Keys.Any(id => !e.EligibleVoterIds.Contains(id)) || e.Ballots.Values.Where(id => id.HasValue).Any(id => !e.CandidateIds.Contains(id!.Value))))
            throw new InvalidOperationException("El guardado contiene mandatos institucionales inválidos.");
        _mandates.AddRange(snapshot.Mandates); _executive.AddRange(snapshot.ExecutiveCouncil); _comptrollers.AddRange(snapshot.Comptrollership);
        _bills.AddRange(snapshot.Bills); _elections.AddRange(snapshot.ElectionHistory); _electionSessions.AddRange(snapshot.ElectionSessions);
    }
}
