namespace ASUL.Core.Environment;

public enum ExtractionProposalStatus { PendingCommunityDecision, Approved, Rejected, Executed }
public enum RestorationStatus { Planned, InProgress, Completed }
public sealed record CommunityConsentVote(Guid NeighborhoodId, int Yes, int No, int Abstentions, string DisclosureVersion, bool InformedConsentConfirmed, int VoteMonth)
{
    public bool IsAffirmative => InformedConsentConfirmed && Yes > No && Yes + No > 0;
}
public sealed record ExtractionProposal(Guid Id, string ResourceName, decimal Amount, string Purpose,
    IReadOnlyList<Guid> AffectedNeighborhoodIds, IReadOnlyDictionary<Guid, CommunityConsentVote> Votes,
    ExtractionProposalStatus Status, int SubmittedMonth, int? ExecutedMonth);
public sealed record ExtractionRecord(Guid ProposalId, string ResourceName, decimal Amount, string Purpose,
    IReadOnlyList<Guid> AffectedNeighborhoodIds, int Month);
public sealed record MaterialPassport(Guid Id, string ProductName, IReadOnlyDictionary<string, decimal> Materials,
    bool Repairable, string EndOfLifeReturnDestination, int PublishedMonth);
public sealed record RestorationProject(Guid Id, string Region, string ResourceName, decimal TargetQuantity,
    RestorationStatus Status, int CreatedMonth, int? CompletedMonth);
public sealed record ResourceSnapshot(string ResourceName, decimal InitialQuantity, decimal RemainingQuantity,
    decimal TotalExtracted, decimal TotalRestored);
public sealed record EnvironmentalManagerSnapshot(IReadOnlyList<ResourceSnapshot> Resources,
    IReadOnlyList<ExtractionProposal> Proposals, IReadOnlyList<ExtractionRecord> Extractions,
    IReadOnlyList<MaterialPassport> MaterialPassports, IReadOnlyList<RestorationProject> RestorationProjects);

/// <summary>Coordinates resource stocks, informed neighborhood consent, material passports and restoration.</summary>
public sealed class EnvironmentalManager
{
    private readonly Dictionary<string, ResourceLedger> _resources = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<ExtractionProposal> _proposals = [];
    private readonly List<ExtractionRecord> _extractions = [];
    private readonly List<MaterialPassport> _passports = [];
    private readonly List<RestorationProject> _restoration = [];
    public IReadOnlyCollection<ResourceLedger> Resources => _resources.Values.ToArray();
    public IReadOnlyList<ExtractionProposal> Proposals => _proposals.AsReadOnly();
    public IReadOnlyList<ExtractionRecord> Extractions => _extractions.AsReadOnly();
    public IReadOnlyList<MaterialPassport> MaterialPassports => _passports.AsReadOnly();
    public IReadOnlyList<RestorationProject> RestorationProjects => _restoration.AsReadOnly();

    public ResourceLedger RegisterResource(string name, decimal initialQuantity)
    {
        var ledger = new ResourceLedger(name, initialQuantity);
        if (!_resources.TryAdd(ledger.ResourceName, ledger)) throw new InvalidOperationException("El recurso ya está registrado.");
        return ledger;
    }

    public ExtractionProposal SubmitExtractionProposal(string resourceName, decimal amount, string purpose,
        IEnumerable<Guid> affectedNeighborhoodIds, int month)
    {
        ArgumentNullException.ThrowIfNull(affectedNeighborhoodIds);
        if (!_resources.ContainsKey(resourceName)) throw new KeyNotFoundException("El recurso no está registrado.");
        if (amount <= 0m || string.IsNullOrWhiteSpace(purpose) || month < 0) throw new ArgumentException("La propuesta de extracción no es válida.");
        Guid[] neighborhoods = affectedNeighborhoodIds.Where(id => id != Guid.Empty).Distinct().Order().ToArray();
        if (neighborhoods.Length == 0) throw new ArgumentException("Debe identificarse al menos una comunidad afectada.", nameof(affectedNeighborhoodIds));
        var proposal = new ExtractionProposal(Guid.NewGuid(), resourceName.Trim(), amount, purpose.Trim(), neighborhoods,
            new Dictionary<Guid, CommunityConsentVote>(), ExtractionProposalStatus.PendingCommunityDecision, month, null);
        _proposals.Add(proposal); return proposal;
    }

    public ExtractionProposal RecordCommunityVote(Guid proposalId, CommunityConsentVote vote)
    {
        ArgumentNullException.ThrowIfNull(vote);
        int index = _proposals.FindIndex(p => p.Id == proposalId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la propuesta de extracción.");
        ExtractionProposal proposal = _proposals[index];
        if (proposal.Status != ExtractionProposalStatus.PendingCommunityDecision) throw new InvalidOperationException("La propuesta ya tiene una decisión final.");
        if (!proposal.AffectedNeighborhoodIds.Contains(vote.NeighborhoodId)) throw new InvalidOperationException("El barrio no figura entre las comunidades afectadas.");
        if (vote.Yes < 0 || vote.No < 0 || vote.Abstentions < 0 || vote.Yes + vote.No + vote.Abstentions == 0 ||
            string.IsNullOrWhiteSpace(vote.DisclosureVersion) || vote.VoteMonth < proposal.SubmittedMonth)
            throw new ArgumentException("La votación necesita resultados, divulgación previa y fecha válidos.");
        if (proposal.Votes.ContainsKey(vote.NeighborhoodId)) throw new InvalidOperationException("El barrio ya registró su voto sobre esta propuesta.");
        var votes = proposal.Votes.ToDictionary(x => x.Key, x => x.Value);
        votes[vote.NeighborhoodId] = vote;
        ExtractionProposalStatus status = ExtractionProposalStatus.PendingCommunityDecision;
        if (votes.Count == proposal.AffectedNeighborhoodIds.Count)
            status = proposal.AffectedNeighborhoodIds.All(id => votes[id].IsAffirmative)
                ? ExtractionProposalStatus.Approved : ExtractionProposalStatus.Rejected;
        _proposals[index] = proposal with { Votes = votes, Status = status };
        return _proposals[index];
    }

    public ExtractionRecord ExecuteExtraction(Guid proposalId, int month)
    {
        int index = _proposals.FindIndex(p => p.Id == proposalId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la propuesta de extracción.");
        ExtractionProposal proposal = _proposals[index];
        if (proposal.Status != ExtractionProposalStatus.Approved) throw new InvalidOperationException("La extracción requiere consentimiento informado afirmativo de todas las comunidades afectadas.");
        if (month < proposal.SubmittedMonth) throw new ArgumentOutOfRangeException(nameof(month));
        ResourceLedger ledger = _resources[proposal.ResourceName];
        var certificate = new ExtractionConsentCertificate(proposal.Id, proposal.ResourceName, proposal.Amount,
            proposal.AffectedNeighborhoodIds, proposal.Votes.Values.All(v => v.IsAffirmative));
        if (!ledger.TryExtract(proposal.Amount, certificate)) throw new InvalidOperationException("La reserva disponible no alcanza la cantidad solicitada.");
        var record = new ExtractionRecord(proposal.Id, proposal.ResourceName, proposal.Amount, proposal.Purpose,
            proposal.AffectedNeighborhoodIds, month);
        _extractions.Add(record);
        _proposals[index] = proposal with { Status = ExtractionProposalStatus.Executed, ExecutedMonth = month };
        return record;
    }

    public MaterialPassport PublishMaterialPassport(string productName, IReadOnlyDictionary<string, decimal> materials,
        bool repairable, string returnDestination, int month)
    {
        ArgumentNullException.ThrowIfNull(materials);
        if (string.IsNullOrWhiteSpace(productName) || materials.Count == 0 || materials.Any(x => string.IsNullOrWhiteSpace(x.Key) || x.Value <= 0m) ||
            string.IsNullOrWhiteSpace(returnDestination) || month < 0)
            throw new ArgumentException("El pasaporte de materiales está incompleto.");
        var passport = new MaterialPassport(Guid.NewGuid(), productName.Trim(), materials.ToDictionary(x => x.Key, x => x.Value),
            repairable, returnDestination.Trim(), month);
        _passports.Add(passport); return passport;
    }

    public RestorationProject CreateRestorationProject(string region, string resourceName, decimal targetQuantity, int month)
    {
        if (string.IsNullOrWhiteSpace(region) || !_resources.ContainsKey(resourceName) || targetQuantity <= 0m || month < 0)
            throw new ArgumentException("El proyecto de restauración no es válido.");
        var project = new RestorationProject(Guid.NewGuid(), region.Trim(), resourceName.Trim(), targetQuantity,
            RestorationStatus.Planned, month, null);
        _restoration.Add(project); return project;
    }

    public RestorationProject CompleteRestorationProject(Guid projectId, int month)
    {
        int index = _restoration.FindIndex(p => p.Id == projectId);
        if (index < 0) throw new KeyNotFoundException("No se encontró el proyecto de restauración.");
        RestorationProject project = _restoration[index];
        if (project.Status == RestorationStatus.Completed) throw new InvalidOperationException("El proyecto ya fue completado.");
        if (month < project.CreatedMonth) throw new ArgumentOutOfRangeException(nameof(month));
        _resources[project.ResourceName].Restore(project.TargetQuantity);
        _restoration[index] = project with { Status = RestorationStatus.Completed, CompletedMonth = month };
        return _restoration[index];
    }

    public EnvironmentalManagerSnapshot CreateSnapshot() => new(
        _resources.Values.Select(r => new ResourceSnapshot(r.ResourceName, r.InitialQuantity, r.RemainingQuantity, r.TotalExtracted, r.TotalRestored)).ToArray(),
        _proposals.ToArray(), _extractions.ToArray(), _passports.ToArray(), _restoration.ToArray());

    public void Restore(EnvironmentalManagerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        _resources.Clear(); _proposals.Clear(); _extractions.Clear(); _passports.Clear(); _restoration.Clear();
        foreach (ResourceSnapshot item in snapshot.Resources)
        {
            var ledger = new ResourceLedger(item.ResourceName, item.InitialQuantity);
            ledger.RestoreState(item.RemainingQuantity, item.TotalExtracted, item.TotalRestored);
            if (!_resources.TryAdd(item.ResourceName, ledger)) throw new InvalidOperationException("El guardado contiene recursos duplicados.");
        }
        foreach (ExtractionProposal proposal in snapshot.Proposals)
        {
            if (!_resources.ContainsKey(proposal.ResourceName) || proposal.Amount <= 0m || proposal.AffectedNeighborhoodIds.Count == 0 ||
                proposal.AffectedNeighborhoodIds.Distinct().Count() != proposal.AffectedNeighborhoodIds.Count ||
                proposal.Votes.Any(v => !proposal.AffectedNeighborhoodIds.Contains(v.Key) || v.Key != v.Value.NeighborhoodId))
                throw new InvalidOperationException("El guardado contiene una propuesta de extracción inconsistente.");
        }
        if (snapshot.Extractions.Any(e => !_resources.ContainsKey(e.ResourceName) || e.Amount <= 0m || e.AffectedNeighborhoodIds.Count == 0))
            throw new InvalidOperationException("El historial de extracciones contiene datos inválidos.");
        foreach (MaterialPassport passport in snapshot.MaterialPassports)
            if (passport.Materials.Count == 0 || passport.Materials.Any(m => m.Value <= 0m)) throw new InvalidOperationException("Un pasaporte de materiales está incompleto.");
        foreach (RestorationProject project in snapshot.RestorationProjects)
            if (!_resources.ContainsKey(project.ResourceName) || project.TargetQuantity <= 0m) throw new InvalidOperationException("Un proyecto de restauración referencia un recurso inválido.");
        _proposals.AddRange(snapshot.Proposals); _extractions.AddRange(snapshot.Extractions); _passports.AddRange(snapshot.MaterialPassports); _restoration.AddRange(snapshot.RestorationProjects);
    }
}

/// <summary>Capability issued only after every affected neighborhood gave informed approval.</summary>
public sealed class ExtractionConsentCertificate
{
    public Guid ProposalId { get; }
    public string ResourceName { get; }
    public decimal Amount { get; }
    public IReadOnlyList<Guid> AffectedNeighborhoodIds { get; }
    internal bool IsValid { get; }
    internal ExtractionConsentCertificate(Guid proposalId, string resourceName, decimal amount, IReadOnlyList<Guid> affectedNeighborhoodIds, bool isValid)
    { ProposalId = proposalId; ResourceName = resourceName; Amount = amount; AffectedNeighborhoodIds = affectedNeighborhoodIds; IsValid = isValid; }
}
