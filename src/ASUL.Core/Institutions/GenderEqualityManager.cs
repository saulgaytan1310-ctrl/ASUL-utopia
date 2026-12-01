namespace ASUL.Core.Institutions;

public enum SelfDescribedGenderCategory { Woman, Man, NonBinary, Undisclosed }
public sealed record CandidateListParityReview(Guid Id, int Women, int Men, int NonBinary, int Undisclosed,
    bool MeetsParity, int ReviewedMonth, string PublicReference);
public sealed record GenderBudgetAudit(Guid Id, int Year, string BudgetArea, string ImpactAssessment,
    string CorrectiveActions, int PublishedMonth);
public sealed record GenderEqualitySnapshot(IReadOnlyList<CandidateListParityReview> CandidateLists,
    IReadOnlyList<GenderBudgetAudit> BudgetAudits);

/// <summary>Stores aggregate equality reviews; it does not infer or assign anyone's gender.</summary>
public sealed class GenderEqualityManager
{
    private readonly List<CandidateListParityReview> _candidateLists = [];
    private readonly List<GenderBudgetAudit> _budgetAudits = [];
    public IReadOnlyList<CandidateListParityReview> CandidateLists => _candidateLists.AsReadOnly();
    public IReadOnlyList<GenderBudgetAudit> BudgetAudits => _budgetAudits.AsReadOnly();

    public CandidateListParityReview ReviewCandidateList(int women, int men, int nonBinary, int undisclosed,
        int month, string publicReference)
    {
        if (women < 0 || men < 0 || nonBinary < 0 || undisclosed < 0 || women + men + nonBinary + undisclosed == 0 ||
            month < 0 || string.IsNullOrWhiteSpace(publicReference))
            throw new ArgumentException("La composición de la lista requiere cantidades y referencia públicas válidas.");
        // For odd-sized lists, a difference of one is the closest possible 50/50 split.
        bool parity = women + men > 0 && Math.Abs(women - men) <= 1;
        var review = new CandidateListParityReview(Guid.NewGuid(), women, men, nonBinary, undisclosed, parity, month, publicReference.Trim());
        _candidateLists.Add(review);
        return review;
    }

    public GenderBudgetAudit PublishBudgetAudit(int year, string budgetArea, string impactAssessment,
        string correctiveActions, int month)
    {
        if (year < 1 || string.IsNullOrWhiteSpace(budgetArea) || string.IsNullOrWhiteSpace(impactAssessment) ||
            string.IsNullOrWhiteSpace(correctiveActions) || month < 0)
            throw new ArgumentException("La auditoría presupuestaria requiere análisis público y acciones correctivas.");
        var audit = new GenderBudgetAudit(Guid.NewGuid(), year, budgetArea.Trim(), impactAssessment.Trim(), correctiveActions.Trim(), month);
        _budgetAudits.Add(audit);
        return audit;
    }

    public GenderEqualitySnapshot CreateSnapshot() => new(_candidateLists.ToArray(), _budgetAudits.ToArray());
    public void Restore(GenderEqualitySnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.CandidateLists.Any(r => r.Id == Guid.Empty || r.Women < 0 || r.Men < 0 || r.NonBinary < 0 || r.Undisclosed < 0 ||
            r.Women + r.Men + r.NonBinary + r.Undisclosed == 0 || r.ReviewedMonth < 0 || string.IsNullOrWhiteSpace(r.PublicReference) ||
            r.MeetsParity != (r.Women + r.Men > 0 && Math.Abs(r.Women - r.Men) <= 1)) ||
            snapshot.BudgetAudits.Any(a => a.Id == Guid.Empty || a.Year < 1 || a.PublishedMonth < 0 || string.IsNullOrWhiteSpace(a.BudgetArea) ||
                string.IsNullOrWhiteSpace(a.ImpactAssessment) || string.IsNullOrWhiteSpace(a.CorrectiveActions)))
            throw new InvalidOperationException("El registro de igualdad de género es inconsistente.");
        _candidateLists.Clear(); _budgetAudits.Clear(); _candidateLists.AddRange(snapshot.CandidateLists); _budgetAudits.AddRange(snapshot.BudgetAudits);
    }
}
