namespace ASUL.Core.Accountability;

public enum AuditAssignmentStatus { Assigned, InProgress, Closed }
public sealed record AuditAccessEvent(Guid AuditorId, int Month, string Action);
public sealed record AuditReportChange(Guid Id, Guid AuthorId, int Sequence, string Section, string ChangeDescription, int Month);
public sealed record AuditReportSignature(Guid AuditorId, int Month, string ReportHash, bool AcceptsResponsibilityForWholeReport);
public sealed record AuditAssignment(Guid Id, Guid AuditedEntityId, string EntityType, string SealedRecordReference,
    IReadOnlyList<Guid> AuditorIds, IReadOnlyList<AuditAccessEvent> AccessEvents,
    IReadOnlyList<AuditReportChange> Changes, IReadOnlyList<AuditReportSignature> Signatures,
    AuditAssignmentStatus Status, int AssignedMonth, int? ClosedMonth);
public sealed record AnonymousIntegrityReport(Guid Id, Guid SubjectId, string Allegation, string EvidenceSummary, int SubmittedMonth);
public sealed record ExternalAuditSample(Guid Id, Guid AuditAssignmentId, Guid ExternalAuditorId, int AssignedMonth,
    bool? DiscrepancyFound, string? Findings, int? ReviewedMonth);
public sealed record AuditWorkflowSnapshot(IReadOnlyList<AuditAssignment> Assignments,
    IReadOnlyList<AnonymousIntegrityReport> AnonymousReports, IReadOnlyList<ExternalAuditSample> ExternalSamples);

/// <summary>Two-person audit teams, individual access/change trails, full-report signatures and random 10% external review.</summary>
public sealed class AuditWorkflowManager
{
    private readonly List<AuditAssignment> _assignments = [];
    private readonly List<AnonymousIntegrityReport> _anonymousReports = [];
    private readonly List<ExternalAuditSample> _externalSamples = [];
    public IReadOnlyList<AuditAssignment> Assignments => _assignments.AsReadOnly();
    public IReadOnlyList<AnonymousIntegrityReport> AnonymousReports => _anonymousReports.AsReadOnly();
    public IReadOnlyList<ExternalAuditSample> ExternalSamples => _externalSamples.AsReadOnly();

    /// <summary>The case is attached to a randomly chosen two-person team in the same operation as assignment.</summary>
    public AuditAssignment AssignTwoAuditors(Guid auditedEntityId, string entityType, string sealedRecordReference,
        IEnumerable<Guid> eligibleTechnicalAuditorIds, int month, Random random)
    {
        ArgumentNullException.ThrowIfNull(eligibleTechnicalAuditorIds); ArgumentNullException.ThrowIfNull(random);
        Guid[] eligible = eligibleTechnicalAuditorIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (auditedEntityId == Guid.Empty || string.IsNullOrWhiteSpace(entityType) || string.IsNullOrWhiteSpace(sealedRecordReference) || month < 0)
            throw new ArgumentException("La auditoría necesita entidad, tipo, expediente sellado y fecha.");
        if (eligible.Length < 2) throw new InvalidOperationException("Se requieren dos auditores técnicos elegibles.");
        Guid[] team = eligible.OrderBy(_ => random.Next()).Take(2).ToArray();
        var assignment = new AuditAssignment(Guid.NewGuid(), auditedEntityId, entityType.Trim(), sealedRecordReference.Trim(),
            team, [], [], [], AuditAssignmentStatus.Assigned, month, null);
        _assignments.Add(assignment);
        return assignment;
    }

    public AuditAssignment RecordAccess(Guid assignmentId, Guid auditorId, int month, string action)
    {
        if (string.IsNullOrWhiteSpace(action) || month < 0) throw new ArgumentException("El acceso requiere acción y fecha.");
        int index = FindAssignment(assignmentId); AuditAssignment item = _assignments[index];
        if (item.Status == AuditAssignmentStatus.Closed || !item.AuditorIds.Contains(auditorId) || month < item.AssignedMonth)
            throw new InvalidOperationException("Solo un auditor asignado puede acceder a un expediente vigente después del sorteo.");
        var access = item.AccessEvents.Append(new AuditAccessEvent(auditorId, month, action.Trim())).ToArray();
        _assignments[index] = item with { AccessEvents = access, Status = AuditAssignmentStatus.InProgress };
        return _assignments[index];
    }

    public AuditAssignment RecordChange(Guid assignmentId, Guid auditorId, string section, string changeDescription, int month)
    {
        if (string.IsNullOrWhiteSpace(section) || string.IsNullOrWhiteSpace(changeDescription) || month < 0)
            throw new ArgumentException("Cada cambio debe identificar sección, contenido y fecha.");
        int index = FindAssignment(assignmentId); AuditAssignment item = _assignments[index];
        if (item.Status == AuditAssignmentStatus.Closed || !item.AuditorIds.Contains(auditorId) ||
            !item.AccessEvents.Any(a => a.AuditorId == auditorId) || month < item.AssignedMonth)
            throw new InvalidOperationException("El cambio requiere acceso previo de un auditor asignado.");
        var change = new AuditReportChange(Guid.NewGuid(), auditorId, item.Changes.Count + 1, section.Trim(), changeDescription.Trim(), month);
        _assignments[index] = item with { Changes = item.Changes.Append(change).ToArray(), Status = AuditAssignmentStatus.InProgress };
        return _assignments[index];
    }

    public AuditAssignment SignReport(Guid assignmentId, Guid auditorId, int month, string reportHash)
    {
        if (string.IsNullOrWhiteSpace(reportHash) || month < 0) throw new ArgumentException("La firma requiere huella del informe y fecha.");
        int index = FindAssignment(assignmentId); AuditAssignment item = _assignments[index];
        if (item.Status == AuditAssignmentStatus.Closed || !item.AuditorIds.Contains(auditorId) ||
            !item.AccessEvents.Any(a => a.AuditorId == auditorId) || item.Signatures.Any(s => s.AuditorId == auditorId) || month < item.AssignedMonth)
            throw new InvalidOperationException("Solo un auditor asignado con acceso previo puede firmar una vez.");
        if (item.Signatures.Any(s => !string.Equals(s.ReportHash, reportHash.Trim(), StringComparison.Ordinal)))
            throw new InvalidOperationException("Ambos auditores deben asumir responsabilidad sobre la misma versión íntegra del informe.");
        var signature = new AuditReportSignature(auditorId, month, reportHash.Trim(), true);
        _assignments[index] = item with { Signatures = item.Signatures.Append(signature).ToArray(), Status = AuditAssignmentStatus.InProgress };
        return _assignments[index];
    }

    public AuditAssignment CloseAudit(Guid assignmentId, int month)
    {
        int index = FindAssignment(assignmentId); AuditAssignment item = _assignments[index];
        if (item.Status == AuditAssignmentStatus.Closed || month < item.AssignedMonth ||
            item.AuditorIds.Any(id => !item.Signatures.Any(s => s.AuditorId == id && s.AcceptsResponsibilityForWholeReport)))
            throw new InvalidOperationException("El cierre requiere la firma responsable de ambos auditores asignados.");
        _assignments[index] = item with { Status = AuditAssignmentStatus.Closed, ClosedMonth = month };
        return _assignments[index];
    }

    public AnonymousIntegrityReport FileAnonymousReport(Guid subjectId, string allegation, string evidenceSummary, int month)
    {
        if (subjectId == Guid.Empty || string.IsNullOrWhiteSpace(allegation) || string.IsNullOrWhiteSpace(evidenceSummary) || month < 0)
            throw new ArgumentException("La denuncia necesita persona investigada, hechos y elementos de prueba.");
        // Intentionally no reporter identity is captured. Anonymous reports are retained like any other report.
        var report = new AnonymousIntegrityReport(Guid.NewGuid(), subjectId, allegation.Trim(), evidenceSummary.Trim(), month);
        _anonymousReports.Add(report);
        return report;
    }

    public IReadOnlyList<ExternalAuditSample> SelectRandomTenPercentForExternalReview(IEnumerable<Guid> closedAssignmentIds,
        IEnumerable<Guid> externalAuditorIds, int month, Random random)
    {
        ArgumentNullException.ThrowIfNull(closedAssignmentIds); ArgumentNullException.ThrowIfNull(externalAuditorIds); ArgumentNullException.ThrowIfNull(random);
        if (month < 0) throw new ArgumentOutOfRangeException(nameof(month));
        Guid[] closed = closedAssignmentIds.Distinct()
            .Where(id => !_externalSamples.Any(sample => sample.AuditAssignmentId == id)).ToArray();
        Guid[] external = externalAuditorIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (closed.Any(id => !_assignments.Any(a => a.Id == id && a.Status == AuditAssignmentStatus.Closed)))
            throw new InvalidOperationException("La muestra solo puede incluir auditorías cerradas.");
        if (closed.Length == 0) return Array.Empty<ExternalAuditSample>();
        if (external.Length == 0) throw new InvalidOperationException("Se necesita un auditor externo sorteado de otra región.");
        int sampleCount = Math.Max(1, (int)Math.Ceiling(closed.Length * 0.10m));
        Guid[] selected = closed.OrderBy(_ => random.Next()).Take(sampleCount).ToArray();
        var created = new List<ExternalAuditSample>();
        foreach (Guid auditId in selected)
        {
            Guid reviewer = external[random.Next(external.Length)];
            var sample = new ExternalAuditSample(Guid.NewGuid(), auditId, reviewer, month, null, null, null);
            _externalSamples.Add(sample); created.Add(sample);
        }
        return created.AsReadOnly();
    }

    public ExternalAuditSample ResolveExternalReview(Guid sampleId, bool discrepancyFound, string findings, int month)
    {
        if (string.IsNullOrWhiteSpace(findings) || month < 0) throw new ArgumentException("La revisión externa requiere hallazgos públicos.");
        int index = _externalSamples.FindIndex(s => s.Id == sampleId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la muestra externa.");
        ExternalAuditSample sample = _externalSamples[index];
        if (sample.ReviewedMonth.HasValue || month < sample.AssignedMonth) throw new InvalidOperationException("La revisión externa ya se resolvió o la fecha es inválida.");
        _externalSamples[index] = sample with { DiscrepancyFound = discrepancyFound, Findings = findings.Trim(), ReviewedMonth = month };
        return _externalSamples[index];
    }

    private int FindAssignment(Guid id)
    {
        int index = _assignments.FindIndex(a => a.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException("No se encontró la asignación de auditoría.");
    }

    public AuditWorkflowSnapshot CreateSnapshot() => new(_assignments.ToArray(), _anonymousReports.ToArray(), _externalSamples.ToArray());
    public void Restore(AuditWorkflowSnapshot snapshot, Func<Guid, bool> residentExists)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(residentExists);
        if (snapshot.Assignments.Any(a => a.Id == Guid.Empty || a.AuditedEntityId == Guid.Empty || a.AssignedMonth < 0 ||
                a.AuditorIds.Count != 2 || a.AuditorIds.Distinct().Count() != 2 ||
                (a.Status != AuditAssignmentStatus.Closed && a.AuditorIds.Any(id => !residentExists(id))) ||
                a.AccessEvents.Any(e => !a.AuditorIds.Contains(e.AuditorId) || e.Month < a.AssignedMonth) ||
                !a.Changes.Select(c => c.Sequence).Order().SequenceEqual(Enumerable.Range(1, a.Changes.Count)) ||
                a.Changes.Any(c => !a.AuditorIds.Contains(c.AuthorId) || !a.AccessEvents.Any(e => e.AuditorId == c.AuthorId && e.Month <= c.Month) || c.Month < a.AssignedMonth) ||
                a.Signatures.Select(s => s.AuditorId).Distinct().Count() != a.Signatures.Count ||
                a.Signatures.Any(s => !a.AuditorIds.Contains(s.AuditorId) || !a.AccessEvents.Any(e => e.AuditorId == s.AuditorId) || s.Month < a.AssignedMonth) ||
                a.Signatures.Select(s => s.ReportHash).Distinct(StringComparer.Ordinal).Count() > 1 ||
                !Enum.IsDefined(a.Status) ||
                (a.Status == AuditAssignmentStatus.Closed && (!a.ClosedMonth.HasValue || a.ClosedMonth.Value < a.AssignedMonth || a.AuditorIds.Any(id => !a.Signatures.Any(s => s.AuditorId == id)))) ||
                (a.Status != AuditAssignmentStatus.Closed && a.ClosedMonth.HasValue)) ||
            snapshot.AnonymousReports.Any(r => r.Id == Guid.Empty || r.SubjectId == Guid.Empty || string.IsNullOrWhiteSpace(r.Allegation) || r.SubmittedMonth < 0) ||
            snapshot.ExternalSamples.Any(s => s.Id == Guid.Empty || !snapshot.Assignments.Any(a => a.Id == s.AuditAssignmentId && a.Status == AuditAssignmentStatus.Closed) ||
                ( !s.ReviewedMonth.HasValue && !residentExists(s.ExternalAuditorId)) || s.ExternalAuditorId == Guid.Empty || s.AssignedMonth < 0 || s.ReviewedMonth.HasValue != s.DiscrepancyFound.HasValue ||
                s.ReviewedMonth.HasValue != !string.IsNullOrWhiteSpace(s.Findings)))
            throw new InvalidOperationException("El flujo de auditoría contiene datos inválidos.");
        _assignments.Clear(); _anonymousReports.Clear(); _externalSamples.Clear();
        _assignments.AddRange(snapshot.Assignments); _anonymousReports.AddRange(snapshot.AnonymousReports); _externalSamples.AddRange(snapshot.ExternalSamples);
    }
}
