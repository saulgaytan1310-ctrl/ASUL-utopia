using System.Globalization;
using System.Security.Cryptography;
using System.Text;

namespace ASUL.Core.Accountability;

public enum OfficialStatus { Active, SuspendedPendingInvestigation, Removed, Disqualified }
public enum AuditFindingStatus { Open, Substantiated, Unsubstantiated, Closed }
public sealed record PublicOfficial(Guid CitizenId, string Office, decimal MonthlySalary, int StartMonth, int EndMonth, OfficialStatus Status);
public sealed record AssetDeclaration(Guid CitizenId, int Year, decimal TotalAssets, string PublicSummary, int Revision, int PublishedMonth);
public sealed record PublicContractRecord(Guid Id, string BuyerInstitution, string Supplier, string Purpose, decimal Amount,
    Guid? ApprovedProposalId, int PublishedMonth, string PublicReference);
public sealed record AuditLogEntry(long Sequence, int Month, Guid ActorId, string Action, string EntityType, Guid EntityId,
    string Details, string PreviousHash, string Hash);
public sealed record AuditFinding(Guid Id, Guid SubjectCitizenId, string Allegation, int OpenedMonth, AuditFindingStatus Status,
    bool SubjectSuspended, string? Resolution, int? ResolvedMonth);
public sealed record ExternalAuditRecord(Guid Id, int Year, string ExternalRegion, IReadOnlyList<Guid> AuditedOfficialIds,
    bool FoundIrregularities, string Findings, int PublishedMonth);
public sealed record PublicAccountabilitySnapshot(
    IReadOnlyList<PublicOfficial> Officials,
    IReadOnlyList<AssetDeclaration> AssetDeclarations,
    IReadOnlyList<PublicContractRecord> Contracts,
    IReadOnlyList<AuditLogEntry> AuditLog,
    IReadOnlyList<AuditFinding> Findings,
    IReadOnlyList<ExternalAuditRecord> ExternalAudits,
    long NextSequence);

/// <summary>Public declarations, published procurement, immutable audit trail and due-process safeguards.</summary>
public sealed class PublicAccountabilityManager
{
    private readonly List<PublicOfficial> _officials = [];
    private readonly List<AssetDeclaration> _assets = [];
    private readonly List<PublicContractRecord> _contracts = [];
    private readonly List<AuditLogEntry> _auditLog = [];
    private readonly List<AuditFinding> _findings = [];
    private readonly List<ExternalAuditRecord> _externalAudits = [];
    private long _nextSequence = 1;

    public IReadOnlyList<PublicOfficial> Officials => _officials.AsReadOnly();
    public IReadOnlyList<AssetDeclaration> AssetDeclarations => _assets.AsReadOnly();
    public IReadOnlyList<PublicContractRecord> Contracts => _contracts.AsReadOnly();
    public IReadOnlyList<AuditLogEntry> AuditLog => _auditLog.AsReadOnly();
    public IReadOnlyList<AuditFinding> Findings => _findings.AsReadOnly();
    public IReadOnlyList<ExternalAuditRecord> ExternalAudits => _externalAudits.AsReadOnly();

    public PublicOfficial RegisterOfficial(Guid citizenId, string office, decimal monthlySalary, decimal lowestPublicWage, int startMonth, int termMonths)
    {
        if (citizenId == Guid.Empty || string.IsNullOrWhiteSpace(office)) throw new ArgumentException("El funcionario y el cargo son obligatorios.");
        if (monthlySalary < 0m || lowestPublicWage <= 0m || startMonth < 0 || termMonths <= 0) throw new ArgumentOutOfRangeException(nameof(monthlySalary));
        if (monthlySalary > checked(lowestPublicWage * 5m)) throw new InvalidOperationException("El sueldo público no puede superar cinco veces el sueldo público más bajo.");
        if (_officials.Any(o => o.CitizenId == citizenId && o.Status == OfficialStatus.Active)) throw new InvalidOperationException("La persona ya ocupa un cargo público activo.");
        var official = new PublicOfficial(citizenId, office.Trim(), monthlySalary, startMonth, checked(startMonth + termMonths), OfficialStatus.Active);
        _officials.Add(official);
        AppendAudit(startMonth, citizenId, "Alta de funcionario", "Funcionario", citizenId, $"Cargo={office.Trim()}; sueldo={monthlySalary}");
        return official;
    }

    public AssetDeclaration PublishAssetDeclaration(Guid citizenId, int year, decimal totalAssets, string publicSummary, int publishedMonth)
    {
        if (citizenId == Guid.Empty || year < 1 || totalAssets < 0m || publishedMonth < 0 || string.IsNullOrWhiteSpace(publicSummary))
            throw new ArgumentOutOfRangeException(nameof(totalAssets));
        int revision = _assets.Where(a => a.CitizenId == citizenId && a.Year == year).Select(a => a.Revision).DefaultIfEmpty(0).Max() + 1;
        var declaration = new AssetDeclaration(citizenId, year, totalAssets, publicSummary.Trim(), revision, publishedMonth);
        _assets.Add(declaration);
        AppendAudit(publishedMonth, citizenId, "Publicación de declaración patrimonial", "Declaración patrimonial", citizenId, $"Año={year}; revisión={revision}; patrimonio={totalAssets}");
        return declaration;
    }

    public PublicContractRecord PublishContract(string buyerInstitution, string supplier, string purpose, decimal amount,
        Guid? approvedProposalId, int month, string publicReference)
    {
        if (string.IsNullOrWhiteSpace(buyerInstitution) || string.IsNullOrWhiteSpace(supplier) || string.IsNullOrWhiteSpace(purpose) ||
            amount <= 0m || month < 0 || string.IsNullOrWhiteSpace(publicReference)) throw new ArgumentException("El contrato necesita institución, proveedor, propósito, importe y referencia pública.");
        var contract = new PublicContractRecord(Guid.NewGuid(), buyerInstitution.Trim(), supplier.Trim(), purpose.Trim(), amount,
            approvedProposalId, month, publicReference.Trim());
        _contracts.Add(contract);
        AppendAudit(month, Guid.Empty, "Publicación de contrato público", "Contrato", contract.Id, $"Proveedor={supplier.Trim()}; importe={amount}; referencia={publicReference.Trim()}");
        return contract;
    }

    public AuditLogEntry AppendAudit(int month, Guid actorId, string action, string entityType, Guid entityId, string details)
    {
        if (month < 0 || string.IsNullOrWhiteSpace(action) || string.IsNullOrWhiteSpace(entityType) || string.IsNullOrWhiteSpace(details))
            throw new ArgumentException("La entrada de auditoría está incompleta.");
        long sequence = _nextSequence++;
        string previousHash = _auditLog.Count == 0 ? "GENESIS" : _auditLog[^1].Hash;
        string cleanAction = action.Trim(); string cleanEntity = entityType.Trim(); string cleanDetails = details.Trim();
        string hash = ComputeAuditHash(sequence, month, actorId, cleanAction, cleanEntity, entityId, cleanDetails, previousHash);
        var entry = new AuditLogEntry(sequence, month, actorId, cleanAction, cleanEntity, entityId, cleanDetails, previousHash, hash);
        _auditLog.Add(entry); return entry;
    }

    public AuditFinding ReportMisconduct(Guid subjectCitizenId, string allegation, int month, bool immediateAuditorRisk = false)
    {
        if (subjectCitizenId == Guid.Empty || string.IsNullOrWhiteSpace(allegation) || month < 0) throw new ArgumentException("La denuncia requiere persona, descripción y fecha.");
        int index = _officials.FindIndex(o => o.CitizenId == subjectCitizenId && o.Status == OfficialStatus.Active);
        bool isOversightAuditor = index >= 0 &&
            (_officials[index].Office.Contains("auditor", StringComparison.OrdinalIgnoreCase) ||
             _officials[index].Office.Contains("contralor", StringComparison.OrdinalIgnoreCase));
        bool suspend = immediateAuditorRisk && isOversightAuditor;
        if (suspend) _officials[index] = _officials[index] with { Status = OfficialStatus.SuspendedPendingInvestigation };
        var finding = new AuditFinding(Guid.NewGuid(), subjectCitizenId, allegation.Trim(), month, AuditFindingStatus.Open, suspend, null, null);
        _findings.Add(finding);
        AppendAudit(month, Guid.Empty, "Apertura de investigación", "Expediente", finding.Id, $"Investigado={subjectCitizenId}; suspensión cautelar={suspend}");
        return finding;
    }

    public AuditFinding ResolveMisconduct(Guid findingId, bool proven, bool removeFromOffice, int month, string resolution)
    {
        if (string.IsNullOrWhiteSpace(resolution) || month < 0) throw new ArgumentException("La resolución debe justificarse.");
        int index = _findings.FindIndex(f => f.Id == findingId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la investigación.");
        AuditFinding finding = _findings[index];
        if (finding.Status != AuditFindingStatus.Open) throw new InvalidOperationException("La investigación ya fue resuelta.");
        AuditFinding updated = finding with { Status = proven ? AuditFindingStatus.Substantiated : AuditFindingStatus.Unsubstantiated,
            Resolution = resolution.Trim(), ResolvedMonth = month };
        _findings[index] = updated;
        int officialIndex = _officials.FindIndex(o => o.CitizenId == finding.SubjectCitizenId &&
            o.Status is not (OfficialStatus.Removed or OfficialStatus.Disqualified));
        if (officialIndex >= 0)
        {
            OfficialStatus status = proven && removeFromOffice ? OfficialStatus.Disqualified : OfficialStatus.Active;
            _officials[officialIndex] = _officials[officialIndex] with { Status = status };
        }
        AppendAudit(month, Guid.Empty, "Resolución de investigación", "Expediente", findingId, resolution.Trim());
        return updated;
    }

    public bool HasUnexplainedAssetIncrease(Guid citizenId, int year, decimal permittedIncreaseWithoutEvidence)
    {
        if (permittedIncreaseWithoutEvidence < 0m) throw new ArgumentOutOfRangeException(nameof(permittedIncreaseWithoutEvidence));
        AssetDeclaration[] history = _assets.Where(a => a.CitizenId == citizenId && a.Year <= year)
            .OrderBy(a => a.Year).ThenBy(a => a.Revision).ToArray();
        if (history.Length < 2) return false;
        return history[^1].TotalAssets - history[^2].TotalAssets > permittedIncreaseWithoutEvidence;
    }

    public IReadOnlyList<Guid> SelectRandomAuditTargets(IEnumerable<Guid> closedAuditIds, Random random)
    {
        ArgumentNullException.ThrowIfNull(closedAuditIds); ArgumentNullException.ThrowIfNull(random);
        Guid[] candidates = closedAuditIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (candidates.Length == 0) return Array.Empty<Guid>();
        int count = Math.Max(1, (int)Math.Ceiling(candidates.Length * 0.10m));
        return candidates.OrderBy(_ => random.Next()).Take(count).ToArray();
    }

    public void CloseExpiredOfficials(int currentMonth)
    {
        if (currentMonth < 0) throw new ArgumentOutOfRangeException(nameof(currentMonth));
        for (int i = 0; i < _officials.Count; i++)
            if (_officials[i].Status == OfficialStatus.Active && _officials[i].EndMonth <= currentMonth)
                _officials[i] = _officials[i] with { Status = OfficialStatus.Removed };
    }

    public void RemoveFromOffice(Guid citizenId, int month, string reason)
    {
        if (string.IsNullOrWhiteSpace(reason) || month < 0) throw new ArgumentException("La salida del cargo debe justificarse.");
        int index = _officials.FindIndex(o => o.CitizenId == citizenId && o.Status == OfficialStatus.Active);
        if (index < 0) throw new InvalidOperationException("No existe un cargo activo para esa persona.");
        _officials[index] = _officials[index] with { Status = OfficialStatus.Removed };
        AppendAudit(month, Guid.Empty, "Salida del cargo", "Funcionario", citizenId, reason.Trim());
    }

    public ExternalAuditRecord RecordExternalAudit(int year, string externalRegion, IEnumerable<Guid> auditedOfficialIds,
        bool foundIrregularities, string findings, int publishedMonth)
    {
        ArgumentNullException.ThrowIfNull(auditedOfficialIds);
        Guid[] subjects = auditedOfficialIds.Where(id => id != Guid.Empty).Distinct().ToArray();
        if (year < 1 || string.IsNullOrWhiteSpace(externalRegion) || subjects.Length == 0 || string.IsNullOrWhiteSpace(findings) || publishedMonth < 0)
            throw new ArgumentException("La auditoría externa requiere año, otra región, personas y resultados.");
        var record = new ExternalAuditRecord(Guid.NewGuid(), year, externalRegion.Trim(), subjects, foundIrregularities, findings.Trim(), publishedMonth);
        _externalAudits.Add(record);
        AppendAudit(publishedMonth, Guid.Empty, "Auditoría externa anual", "Auditoría externa", record.Id, $"Región={externalRegion.Trim()}; hallazgos={foundIrregularities}");
        return record;
    }

    private static string ComputeAuditHash(long sequence, int month, Guid actorId, string action, string entityType,
        Guid entityId, string details, string previousHash)
    {
        static string Part(string value) => $"{value.Length}:{value}";
        string canonical = string.Join("|", sequence.ToString(CultureInfo.InvariantCulture), month.ToString(CultureInfo.InvariantCulture),
            actorId.ToString("D"), Part(action), Part(entityType), entityId.ToString("D"), Part(details), Part(previousHash));
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(canonical)));
    }

    public PublicAccountabilitySnapshot CreateSnapshot() => new(_officials.ToArray(), _assets.ToArray(), _contracts.ToArray(), _auditLog.ToArray(), _findings.ToArray(), _externalAudits.ToArray(), _nextSequence);
    public void Restore(PublicAccountabilitySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.NextSequence < 1 || snapshot.AuditLog.Select(a => a.Sequence).Distinct().Count() != snapshot.AuditLog.Count ||
            !snapshot.AuditLog.OrderBy(a => a.Sequence).Select(a => a.Sequence).SequenceEqual(Enumerable.Range(1, snapshot.AuditLog.Count).Select(i => (long)i)) ||
            snapshot.NextSequence <= snapshot.AuditLog.Count)
            throw new InvalidOperationException("La bitácora pública no es secuencial o fue alterada.");
        string expectedPreviousHash = "GENESIS";
        foreach (AuditLogEntry entry in snapshot.AuditLog.OrderBy(a => a.Sequence))
        {
            string expectedHash = ComputeAuditHash(entry.Sequence, entry.Month, entry.ActorId, entry.Action,
                entry.EntityType, entry.EntityId, entry.Details, expectedPreviousHash);
            if (!string.Equals(entry.PreviousHash, expectedPreviousHash, StringComparison.Ordinal) ||
                !string.Equals(entry.Hash, expectedHash, StringComparison.Ordinal))
                throw new InvalidOperationException("La cadena de integridad de la bitácora pública no coincide.");
            expectedPreviousHash = entry.Hash;
        }
        _officials.Clear(); _assets.Clear(); _contracts.Clear(); _auditLog.Clear(); _findings.Clear(); _externalAudits.Clear();
        _officials.AddRange(snapshot.Officials); _assets.AddRange(snapshot.AssetDeclarations); _contracts.AddRange(snapshot.Contracts);
        _auditLog.AddRange(snapshot.AuditLog); _findings.AddRange(snapshot.Findings); _externalAudits.AddRange(snapshot.ExternalAudits); _nextSequence = snapshot.NextSequence;
    }
}
