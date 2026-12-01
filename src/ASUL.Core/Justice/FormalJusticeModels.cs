namespace ASUL.Core.Justice;

public enum OffenseType { Theft, FamilyViolence, NegligentHomicide, IntentionalHomicide, Other }
public enum FormalProceedingStatus { Investigation, AwaitingTrial, AwaitingSentence, Sentenced, Acquitted, Appealed, RetrialOrdered, Closed }
public enum AppealDecision { Pending, Upheld, QuashedAndRetrialOrdered }
public sealed record PenaltyRange(OffenseType Offense, int MinimumMonths, int MaximumMonths, string LegalReference);
public sealed record ProtectiveMeasure(Guid Id, Guid ProceedingId, Guid ProtectedPersonId, Guid RestrictedPersonId,
    bool ExcludeFromSharedHome, bool ShelterAndPsychologicalSupport, int IssuedMonth, int? ReviewMonth, bool Active);
public sealed record FormalProceeding(Guid Id, string Summary, OffenseType Offense, CaseSeverity Severity,
    Guid DefendantId, IReadOnlyList<Guid> VictimIds, Guid ProsecutorId, Guid PublicDefenderId,
    IReadOnlyList<Guid> JudgeIds, IReadOnlyList<Guid> JurorIds, int OpenedMonth, FormalProceedingStatus Status,
    int? GuiltyVotes, int? NotGuiltyVotes, int? SentenceMonths, bool DeathPenalty, string? SentenceRationale,
    AppealDecision AppealStatus, int? AppealMonth, bool RetrialRequired);
public sealed record JusticeSystemSnapshot(IReadOnlyList<FormalProceeding> Proceedings,
    IReadOnlyList<ProtectiveMeasure> ProtectiveMeasures, IReadOnlyList<PenaltyRange> PenaltyRanges);
