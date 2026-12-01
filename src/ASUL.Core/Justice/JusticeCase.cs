namespace ASUL.Core.Justice;

public enum CaseSeverity { Minor, Moderate, Serious }
public enum JusticeCaseStatus { Open, RestorativeProcess, ReferredToFormalJustice, Resolved }

/// <summary>A restorative process requires individual, revocable consent from every required participant.</summary>
public sealed class JusticeCase
{
    private readonly HashSet<Guid> _requiredParties = [];
    private readonly Dictionary<Guid, bool> _partyConsents = [];
    private bool _legacyAllPartiesConsent;
    public Guid Id { get; }
    public string Summary { get; }
    public CaseSeverity Severity { get; }
    public IReadOnlySet<Guid> RequiredParties => _requiredParties.ToHashSet();
    public IReadOnlyDictionary<Guid, bool> PartyConsents => new Dictionary<Guid, bool>(_partyConsents);
    public bool AllRequiredPartiesConsent => _requiredParties.Count == 0
        ? _legacyAllPartiesConsent
        : _requiredParties.All(id => _partyConsents.TryGetValue(id, out bool consent) && consent);
    public JusticeCaseStatus Status { get; private set; } = JusticeCaseStatus.Open;

    public JusticeCase(string summary, CaseSeverity severity) : this(Guid.NewGuid(), summary, severity, []) { }

    public JusticeCase(string summary, CaseSeverity severity, IEnumerable<Guid> requiredPartyIds)
        : this(Guid.NewGuid(), summary, severity, requiredPartyIds) { }

    private JusticeCase(Guid id, string summary, CaseSeverity severity, IEnumerable<Guid> requiredPartyIds)
    {
        if (id == Guid.Empty) throw new ArgumentException("El identificador del caso es inválido.", nameof(id));
        ArgumentNullException.ThrowIfNull(requiredPartyIds);
        if (string.IsNullOrWhiteSpace(summary)) throw new ArgumentException("La descripción del caso es obligatoria.", nameof(summary));
        if (!Enum.IsDefined(severity)) throw new ArgumentOutOfRangeException(nameof(severity));
        Id = id; Summary = summary.Trim(); Severity = severity;
        foreach (Guid partyId in requiredPartyIds)
        {
            if (partyId == Guid.Empty || !_requiredParties.Add(partyId)) throw new ArgumentException("Las partes requeridas contienen identificadores inválidos o duplicados.", nameof(requiredPartyIds));
        }
    }

    /// <summary>Compatibility bridge for v4 cases that did not store individual participants.</summary>
    public void SetConsent(bool consent)
    {
        if (_requiredParties.Count > 0) throw new InvalidOperationException("Este caso requiere consentimiento individual de cada parte.");
        _legacyAllPartiesConsent = consent;
    }

    public void SetPartyConsent(Guid partyId, bool consent)
    {
        if (!_requiredParties.Contains(partyId)) throw new InvalidOperationException("La persona no figura como parte requerida del proceso.");
        if (Status is not (JusticeCaseStatus.Open or JusticeCaseStatus.RestorativeProcess))
            throw new InvalidOperationException("El consentimiento solo puede registrarse o retirarse antes de remitir el caso a justicia formal o resolverlo.");
        _partyConsents[partyId] = consent;
        // Restorative participation is voluntary throughout the process. A withdrawal pauses
        // mediation and returns the case to the open state so the parties can decide what follows.
        if (!consent && Status == JusticeCaseStatus.RestorativeProcess)
            Status = JusticeCaseStatus.Open;
    }

    internal void SetStatus(JusticeCaseStatus status)
    {
        if (!Enum.IsDefined(status)) throw new ArgumentOutOfRangeException(nameof(status));
        Status = status;
    }

    public JusticeCaseSnapshot CreateSnapshot() => new(
        Id, Summary, Severity, _requiredParties.ToArray(), new Dictionary<Guid, bool>(_partyConsents),
        _legacyAllPartiesConsent, Status);

    public static JusticeCase Restore(JusticeCaseSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.RequiredParties is null || snapshot.PartyConsents is null ||
            !Enum.IsDefined(snapshot.Severity) || !Enum.IsDefined(snapshot.Status) ||
            snapshot.RequiredParties.Distinct().Count() != snapshot.RequiredParties.Count ||
            snapshot.RequiredParties.Any(id => id == Guid.Empty) ||
            snapshot.PartyConsents.Keys.Any(id => !snapshot.RequiredParties.Contains(id)))
            throw new InvalidOperationException("El caso restaurativo guardado contiene partes o consentimientos inválidos.");

        var restored = new JusticeCase(snapshot.Id, snapshot.Summary, snapshot.Severity, snapshot.RequiredParties);
        foreach (var consent in snapshot.PartyConsents) restored._partyConsents.Add(consent.Key, consent.Value);
        restored._legacyAllPartiesConsent = snapshot.LegacyAllPartiesConsent;
        restored.Status = snapshot.Status;
        if (restored.Status == JusticeCaseStatus.RestorativeProcess &&
            (restored.Severity == CaseSeverity.Serious || !restored.AllRequiredPartiesConsent))
            throw new InvalidOperationException("Un caso restaurativo activo carece de consentimiento válido o es grave.");
        return restored;
    }
}

public sealed record JusticeCaseSnapshot(Guid Id, string Summary, CaseSeverity Severity,
    IReadOnlyList<Guid> RequiredParties, IReadOnlyDictionary<Guid, bool> PartyConsents,
    bool LegacyAllPartiesConsent, JusticeCaseStatus Status);
