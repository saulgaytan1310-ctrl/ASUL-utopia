namespace ASUL.Core.Institutions;

public enum BioethicsInterventionType { MedicalTreatment, GeneticIntervention, HumanResearch, ReproductiveHealth, Other }
public enum BioethicsStatus { Submitted, Approved, Rejected, Withdrawn }
public sealed record BioethicsReview(Guid Id, string InterventionName, BioethicsInterventionType Type,
    string PublicPurpose, string ConsentReference, string IndependentClinicalReviewReference,
    bool DiscriminatoryPurpose, Guid ResponsibleHumanDecisionMaker, BioethicsStatus Status,
    int SubmittedMonth, string? DecisionRationale, int? DecisionMonth);
public sealed record BioethicsSnapshot(IReadOnlyList<BioethicsReview> Reviews);

/// <summary>Records ethical safeguards without collecting personal medical or genetic data.</summary>
public sealed class BioethicsManager
{
    private readonly List<BioethicsReview> _reviews = [];
    public IReadOnlyList<BioethicsReview> Reviews => _reviews.AsReadOnly();

    public BioethicsReview Submit(string interventionName, BioethicsInterventionType type, string publicPurpose,
        string consentReference, string independentClinicalReviewReference, bool discriminatoryPurpose,
        Guid responsibleHumanDecisionMaker, int month)
    {
        if (string.IsNullOrWhiteSpace(interventionName) || !Enum.IsDefined(type) || string.IsNullOrWhiteSpace(publicPurpose) ||
            string.IsNullOrWhiteSpace(consentReference) || string.IsNullOrWhiteSpace(independentClinicalReviewReference) ||
            responsibleHumanDecisionMaker == Guid.Empty || month < 0)
            throw new ArgumentException("La revisión bioética requiere consentimiento informado, evaluación clínica y responsable humano.");
        if (discriminatoryPurpose) throw new InvalidOperationException("No se permiten intervenciones médicas o genéticas con fines discriminatorios.");
        var review = new BioethicsReview(Guid.NewGuid(), interventionName.Trim(), type, publicPurpose.Trim(), consentReference.Trim(),
            independentClinicalReviewReference.Trim(), false, responsibleHumanDecisionMaker, BioethicsStatus.Submitted, month, null, null);
        _reviews.Add(review);
        return review;
    }

    public BioethicsReview Resolve(Guid reviewId, bool approved, string rationale, int month)
    {
        if (string.IsNullOrWhiteSpace(rationale) || month < 0) throw new ArgumentException("La resolución debe estar motivada.");
        int index = _reviews.FindIndex(r => r.Id == reviewId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la revisión bioética.");
        BioethicsReview current = _reviews[index];
        if (current.Status != BioethicsStatus.Submitted) throw new InvalidOperationException("La revisión ya fue resuelta.");
        if (month < current.SubmittedMonth) throw new ArgumentOutOfRangeException(nameof(month));
        _reviews[index] = current with { Status = approved ? BioethicsStatus.Approved : BioethicsStatus.Rejected,
            DecisionRationale = rationale.Trim(), DecisionMonth = month };
        return _reviews[index];
    }

    public BioethicsSnapshot CreateSnapshot() => new(_reviews.ToArray());
    public void Restore(BioethicsSnapshot snapshot, Func<Guid, bool> residentExists)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(residentExists);
        if (snapshot.Reviews.Any(r => r.Id == Guid.Empty || r.ResponsibleHumanDecisionMaker == Guid.Empty ||
            (r.Status == BioethicsStatus.Submitted && !residentExists(r.ResponsibleHumanDecisionMaker)) || r.DiscriminatoryPurpose || r.SubmittedMonth < 0 ||
            r.Status is not (BioethicsStatus.Submitted or BioethicsStatus.Approved or BioethicsStatus.Rejected or BioethicsStatus.Withdrawn) ||
            r.DecisionMonth.HasValue != !string.IsNullOrWhiteSpace(r.DecisionRationale) ||
            (r.DecisionMonth.HasValue && (r.DecisionMonth < r.SubmittedMonth || r.Status == BioethicsStatus.Submitted))))
            throw new InvalidOperationException("El registro bioético contiene datos inválidos.");
        _reviews.Clear(); _reviews.AddRange(snapshot.Reviews);
    }
}
