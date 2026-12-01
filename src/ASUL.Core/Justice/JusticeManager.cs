namespace ASUL.Core.Justice;

/// <summary>Restorative justice is voluntary and does not replace formal safeguards for serious cases.</summary>
public sealed class JusticeManager
{
    private readonly List<JusticeCase> _cases = [];
    public IReadOnlyList<JusticeCase> Cases => _cases.AsReadOnly();

    public JusticeCase OpenCase(string summary, CaseSeverity severity)
    {
        var justiceCase = new JusticeCase(summary, severity);
        _cases.Add(justiceCase);
        return justiceCase;
    }

    public JusticeCase OpenCase(string summary, CaseSeverity severity, IEnumerable<Guid> requiredPartyIds)
    {
        var justiceCase = new JusticeCase(summary, severity, requiredPartyIds);
        _cases.Add(justiceCase);
        return justiceCase;
    }

    public bool TryStartRestorativeProcess(Guid caseId)
    {
        JusticeCase justiceCase = _cases.FirstOrDefault(c => c.Id == caseId)
            ?? throw new KeyNotFoundException("No se encontró el caso.");
        if (justiceCase.Status != JusticeCaseStatus.Open || justiceCase.Severity == CaseSeverity.Serious || !justiceCase.AllRequiredPartiesConsent)
            return false;
        justiceCase.SetStatus(JusticeCaseStatus.RestorativeProcess);
        return true;
    }

    public void ReferToFormalJustice(Guid caseId)
    {
        JusticeCase justiceCase = _cases.FirstOrDefault(c => c.Id == caseId)
            ?? throw new KeyNotFoundException("No se encontró el caso.");
        justiceCase.SetStatus(JusticeCaseStatus.ReferredToFormalJustice);
    }

    public void ResolveRestorativeCase(Guid caseId)
    {
        JusticeCase justiceCase = _cases.FirstOrDefault(c => c.Id == caseId)
            ?? throw new KeyNotFoundException("No se encontró el caso.");
        if (justiceCase.Status != JusticeCaseStatus.RestorativeProcess)
            throw new InvalidOperationException("Solo puede cerrarse un proceso restaurativo iniciado.");
        justiceCase.SetStatus(JusticeCaseStatus.Resolved);
    }

    public JusticeManagerSnapshot CreateSnapshot() => new(_cases.Select(c => c.CreateSnapshot()).ToArray());

    public void Restore(JusticeManagerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.Cases is null || snapshot.Cases.Select(c => c.Id).Distinct().Count() != snapshot.Cases.Count)
            throw new InvalidOperationException("El historial restaurativo guardado contiene identificadores duplicados o es inválido.");
        JusticeCase[] restored = snapshot.Cases.Select(JusticeCase.Restore).ToArray();
        _cases.Clear();
        _cases.AddRange(restored);
    }
}

public sealed record JusticeManagerSnapshot(IReadOnlyList<JusticeCaseSnapshot> Cases);
