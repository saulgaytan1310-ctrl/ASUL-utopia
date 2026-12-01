namespace ASUL.Core.Justice;

/// <summary>Formal justice safeguards: independent prosecution, public defense, citizen juries, career judges and appeal.</summary>
public sealed class JusticeSystem
{
    private readonly List<FormalProceeding> _proceedings = [];
    private readonly List<ProtectiveMeasure> _protectiveMeasures = [];
    private readonly Dictionary<OffenseType, PenaltyRange> _penalties = [];
    public IReadOnlyList<FormalProceeding> Proceedings => _proceedings.AsReadOnly();
    public IReadOnlyList<ProtectiveMeasure> ProtectiveMeasures => _protectiveMeasures.AsReadOnly();
    public IReadOnlyList<PenaltyRange> PenaltyRanges => _penalties.Values.OrderBy(p => p.Offense).ToArray();

    public PenaltyRange ConfigurePenaltyRange(OffenseType offense, int minimumMonths, int maximumMonths, string approvedLegalReference)
    {
        if (!Enum.IsDefined(offense) || minimumMonths < 0 || maximumMonths < minimumMonths || string.IsNullOrWhiteSpace(approvedLegalReference))
            throw new ArgumentException("La escala de sanciones requiere límites válidos y referencia a una ley aprobada.");
        var range = new PenaltyRange(offense, minimumMonths, maximumMonths, approvedLegalReference.Trim());
        _penalties[offense] = range;
        return range;
    }

    public FormalProceeding OpenProceeding(string summary, OffenseType offense, CaseSeverity severity,
        Guid defendantId, IEnumerable<Guid> victimIds, Guid prosecutorId, Guid publicDefenderId,
        int month, bool immediateFamilySafetyRisk = false)
    {
        ArgumentNullException.ThrowIfNull(victimIds);
        Guid[] victims = victimIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (string.IsNullOrWhiteSpace(summary) || !Enum.IsDefined(offense) || !Enum.IsDefined(severity) ||
            defendantId == Guid.Empty || prosecutorId == Guid.Empty || publicDefenderId == Guid.Empty ||
            prosecutorId == publicDefenderId || victims.Contains(defendantId) || month < 0)
            throw new ArgumentException("El expediente formal tiene datos inválidos o carece de defensa independiente.");
        var proceeding = new FormalProceeding(Guid.NewGuid(), summary.Trim(), offense, severity, defendantId, victims,
            prosecutorId, publicDefenderId, [], [], month, FormalProceedingStatus.Investigation,
            null, null, null, false, null, AppealDecision.Pending, null, false);
        _proceedings.Add(proceeding);
        if (offense == OffenseType.FamilyViolence && immediateFamilySafetyRisk)
        {
            foreach (Guid victim in victims)
                _protectiveMeasures.Add(new ProtectiveMeasure(Guid.NewGuid(), proceeding.Id, victim, defendantId,
                    true, true, month, null, true));
        }
        return proceeding;
    }

    public FormalProceeding AssignTrialBySortition(Guid proceedingId, IEnumerable<Guid> eligibleJudges,
        IEnumerable<Guid> eligibleJurors, Random random)
    {
        ArgumentNullException.ThrowIfNull(eligibleJudges); ArgumentNullException.ThrowIfNull(eligibleJurors); ArgumentNullException.ThrowIfNull(random);
        int index = FindIndex(proceedingId); FormalProceeding p = _proceedings[index];
        if (p.Status != FormalProceedingStatus.Investigation && p.Status != FormalProceedingStatus.RetrialOrdered)
            throw new InvalidOperationException("El expediente no está listo para asignación de tribunal.");
        Guid[] judges = eligibleJudges.Where(id => id != Guid.Empty && id != p.DefendantId && id != p.ProsecutorId && id != p.PublicDefenderId).Distinct().ToArray();
        Guid[] jurors = eligibleJurors.Where(id => id != Guid.Empty && id != p.DefendantId && id != p.ProsecutorId && id != p.PublicDefenderId).Distinct().ToArray();
        if (judges.Length < 3 || jurors.Length < 7) throw new InvalidOperationException("Se requieren tres jueces de carrera y siete jurados elegibles.");
        Guid[] selectedJudges = judges.OrderBy(_ => random.Next()).Take(3).ToArray();
        HashSet<Guid> selectedSet = selectedJudges.ToHashSet();
        Guid[] selectedJurors = jurors.Where(id => !selectedSet.Contains(id)).OrderBy(_ => random.Next()).Take(7).ToArray();
        if (selectedJurors.Length != 7) throw new InvalidOperationException("No hay suficientes jurados independientes del tribunal.");
        var updated = p with { JudgeIds = selectedJudges, JurorIds = selectedJurors, Status = FormalProceedingStatus.AwaitingTrial,
            GuiltyVotes = null, NotGuiltyVotes = null, SentenceMonths = null, SentenceRationale = null, RetrialRequired = false,
            AppealStatus = AppealDecision.Pending, AppealMonth = null };
        _proceedings[index] = updated; return updated;
    }

    /// <summary>The citizen jury decides guilt; judges do not replace its verdict.</summary>
    public FormalProceeding RecordJuryVerdict(Guid proceedingId, int guiltyVotes, int notGuiltyVotes)
    {
        int index = FindIndex(proceedingId); FormalProceeding p = _proceedings[index];
        if (p.Status != FormalProceedingStatus.AwaitingTrial || p.JurorIds.Count != 7) throw new InvalidOperationException("No hay un jurado asignado a este juicio.");
        if (guiltyVotes < 0 || notGuiltyVotes < 0 || guiltyVotes + notGuiltyVotes != 7) throw new ArgumentOutOfRangeException(nameof(guiltyVotes), "El resultado debe incluir exactamente siete votos.");
        FormalProceedingStatus status = guiltyVotes > notGuiltyVotes ? FormalProceedingStatus.AwaitingSentence : FormalProceedingStatus.Acquitted;
        _proceedings[index] = p with { GuiltyVotes = guiltyVotes, NotGuiltyVotes = notGuiltyVotes, Status = status };
        return _proceedings[index];
    }

    public FormalProceeding SetSentence(Guid proceedingId, int sentenceMonths, string rationale, bool removePoliticalRights)
    {
        int index = FindIndex(proceedingId); FormalProceeding p = _proceedings[index];
        if (p.Status != FormalProceedingStatus.AwaitingSentence || p.JudgeIds.Count != 3) throw new InvalidOperationException("El jurado no declaró culpabilidad o no hay tribunal colegiado.");
        if (string.IsNullOrWhiteSpace(rationale)) throw new ArgumentException("La sentencia debe estar motivada.", nameof(rationale));
        if (!_penalties.TryGetValue(p.Offense, out PenaltyRange? range))
            throw new InvalidOperationException("No existe una escala legal publicada para este delito.");
        if (sentenceMonths < range.MinimumMonths || sentenceMonths > range.MaximumMonths) throw new ArgumentOutOfRangeException(nameof(sentenceMonths), "La sanción debe estar dentro de la escala legal publicada.");
        _proceedings[index] = p with { Status = FormalProceedingStatus.Sentenced, SentenceMonths = sentenceMonths,
            DeathPenalty = false, SentenceRationale = rationale.Trim() + (removePoliticalRights ? " Se suspenden temporalmente los derechos políticos durante el cumplimiento." : string.Empty) };
        return _proceedings[index];
    }

    public FormalProceeding FileAppeal(Guid proceedingId, int month)
    {
        int index = FindIndex(proceedingId); FormalProceeding p = _proceedings[index];
        if (p.Status is not (FormalProceedingStatus.Sentenced or FormalProceedingStatus.Acquitted)) throw new InvalidOperationException("Solo una sentencia o absolución puede apelarse.");
        if (month < p.OpenedMonth) throw new ArgumentOutOfRangeException(nameof(month));
        _proceedings[index] = p with { Status = FormalProceedingStatus.Appealed, AppealStatus = AppealDecision.Pending, AppealMonth = month };
        return _proceedings[index];
    }

    public FormalProceeding ResolveAppeal(Guid proceedingId, bool upholdDecision)
    {
        int index = FindIndex(proceedingId); FormalProceeding p = _proceedings[index];
        if (p.Status != FormalProceedingStatus.Appealed) throw new InvalidOperationException("No existe una apelación pendiente.");
        _proceedings[index] = p with
        {
            Status = upholdDecision ? FormalProceedingStatus.Closed : FormalProceedingStatus.RetrialOrdered,
            AppealStatus = upholdDecision ? AppealDecision.Upheld : AppealDecision.QuashedAndRetrialOrdered,
            RetrialRequired = !upholdDecision
        };
        return _proceedings[index];
    }

    public ProtectiveMeasure ReviewProtectiveMeasure(Guid measureId, bool keepActive, int reviewMonth)
    {
        int index = _protectiveMeasures.FindIndex(m => m.Id == measureId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la medida de protección.");
        ProtectiveMeasure measure = _protectiveMeasures[index];
        if (reviewMonth < measure.IssuedMonth) throw new ArgumentOutOfRangeException(nameof(reviewMonth));
        _protectiveMeasures[index] = measure with { Active = keepActive, ReviewMonth = reviewMonth };
        return _protectiveMeasures[index];
    }

    private int FindIndex(Guid id)
    {
        int index = _proceedings.FindIndex(p => p.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException("No se encontró el proceso judicial.");
    }

    public JusticeSystemSnapshot CreateSnapshot() => new(_proceedings.ToArray(), _protectiveMeasures.ToArray(), PenaltyRanges);
    public void Restore(JusticeSystemSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.PenaltyRanges.Select(r => r.Offense).Distinct().Count() != snapshot.PenaltyRanges.Count ||
            snapshot.PenaltyRanges.Any(r => !Enum.IsDefined(r.Offense) || r.MinimumMonths < 0 || r.MaximumMonths < r.MinimumMonths || string.IsNullOrWhiteSpace(r.LegalReference)))
            throw new InvalidOperationException("Las escalas de sanción guardadas son inválidas.");
        foreach (FormalProceeding p in snapshot.Proceedings)
        {
            if (p.Id == Guid.Empty || p.DefendantId == Guid.Empty || p.ProsecutorId == Guid.Empty || p.PublicDefenderId == Guid.Empty ||
                p.DeathPenalty || p.JudgeIds.Distinct().Count() != p.JudgeIds.Count || p.JurorIds.Distinct().Count() != p.JurorIds.Count ||
                p.JudgeIds.Intersect(p.JurorIds).Any() || p.SentenceMonths < 0)
                throw new InvalidOperationException("El guardado contiene un proceso judicial inválido.");
        }
        _proceedings.Clear(); _protectiveMeasures.Clear(); _penalties.Clear();
        foreach (PenaltyRange range in snapshot.PenaltyRanges) _penalties.Add(range.Offense, range);
        _proceedings.AddRange(snapshot.Proceedings); _protectiveMeasures.AddRange(snapshot.ProtectiveMeasures);
    }
}
