namespace ASUL.Core.Institutions;

public enum ScientificAdviceArea { Technology, Health, Environment, Energy, Agriculture, SocialPolicy, Other }
public sealed record ScienceAdvisor(Guid CitizenId, string Specialty, int RegisteredMonth, bool IsActive);
public sealed record ScientificRecommendation(Guid Id, string Title, ScientificAdviceArea Area, string Assessment,
    string Uncertainties, IReadOnlyList<Guid> AdvisorIds, int SubmittedMonth, Guid? DecisionMakerId,
    bool? AcceptedByGovernment, string? GovernmentResponse, int? ResponseMonth);
public sealed record ScienceCouncilSnapshot(IReadOnlyList<ScienceAdvisor> Advisors,
    IReadOnlyList<ScientificRecommendation> Recommendations);

/// <summary>Independent expert advice. Recommendations are non-binding; elected institutions remain responsible for decisions.</summary>
public sealed class ScienceCouncilManager
{
    private readonly List<ScienceAdvisor> _advisors = [];
    private readonly List<ScientificRecommendation> _recommendations = [];
    public IReadOnlyList<ScienceAdvisor> Advisors => _advisors.AsReadOnly();
    public IReadOnlyList<ScientificRecommendation> Recommendations => _recommendations.AsReadOnly();

    public ScienceAdvisor RegisterAdvisor(Guid citizenId, string specialty, int month)
    {
        if (citizenId == Guid.Empty || string.IsNullOrWhiteSpace(specialty) || month < 0)
            throw new ArgumentException("La persona asesora, su especialidad y la fecha son obligatorias.");
        if (_advisors.Any(a => a.CitizenId == citizenId && a.IsActive))
            throw new InvalidOperationException("La persona ya forma parte del Consejo Científico.");
        var advisor = new ScienceAdvisor(citizenId, specialty.Trim(), month, true);
        _advisors.Add(advisor);
        return advisor;
    }

    public void RemoveAdvisor(Guid citizenId)
    {
        int index = _advisors.FindLastIndex(a => a.CitizenId == citizenId && a.IsActive);
        if (index < 0) throw new KeyNotFoundException("No se encontró una persona asesora activa.");
        _advisors[index] = _advisors[index] with { IsActive = false };
    }

    public ScientificRecommendation SubmitRecommendation(string title, ScientificAdviceArea area, string assessment,
        string uncertainties, IEnumerable<Guid> advisorIds, int month)
    {
        ArgumentNullException.ThrowIfNull(advisorIds);
        Guid[] authors = advisorIds.Distinct().ToArray();
        if (string.IsNullOrWhiteSpace(title) || !Enum.IsDefined(area) || string.IsNullOrWhiteSpace(assessment) ||
            string.IsNullOrWhiteSpace(uncertainties) || authors.Length == 0 || month < 0 ||
            authors.Any(id => !_advisors.Any(a => a.CitizenId == id && a.IsActive)))
            throw new ArgumentException("La recomendación requiere título, análisis, incertidumbres y asesores activos.");
        var item = new ScientificRecommendation(Guid.NewGuid(), title.Trim(), area, assessment.Trim(), uncertainties.Trim(),
            authors, month, null, null, null, null);
        _recommendations.Add(item);
        return item;
    }

    public ScientificRecommendation RecordGovernmentResponse(Guid recommendationId, Guid decisionMakerId,
        bool accepted, string response, int month)
    {
        if (decisionMakerId == Guid.Empty || string.IsNullOrWhiteSpace(response) || month < 0)
            throw new ArgumentException("La respuesta debe identificar a una persona responsable y justificar la decisión.");
        int index = _recommendations.FindIndex(r => r.Id == recommendationId);
        if (index < 0) throw new KeyNotFoundException("No se encontró la recomendación científica.");
        ScientificRecommendation item = _recommendations[index];
        if (item.DecisionMakerId.HasValue) throw new InvalidOperationException("La recomendación ya tiene una respuesta institucional.");
        if (month < item.SubmittedMonth) throw new ArgumentOutOfRangeException(nameof(month));
        _recommendations[index] = item with { DecisionMakerId = decisionMakerId, AcceptedByGovernment = accepted,
            GovernmentResponse = response.Trim(), ResponseMonth = month };
        return _recommendations[index];
    }

    public ScienceCouncilSnapshot CreateSnapshot() => new(_advisors.ToArray(), _recommendations.ToArray());
    public void Restore(ScienceCouncilSnapshot snapshot, Func<Guid, bool> residentExists)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(residentExists);
        if (snapshot.Advisors.Any(a => a.CitizenId == Guid.Empty || string.IsNullOrWhiteSpace(a.Specialty) || a.RegisteredMonth < 0 || (a.IsActive && !residentExists(a.CitizenId))) ||
            snapshot.Recommendations.Any(r => r.Id == Guid.Empty || r.AdvisorIds.Count == 0 || r.AdvisorIds.Distinct().Count() != r.AdvisorIds.Count ||
                r.AdvisorIds.Any(id => !snapshot.Advisors.Any(a => a.CitizenId == id)) || r.SubmittedMonth < 0 ||
                r.ResponseMonth.HasValue != r.DecisionMakerId.HasValue || r.ResponseMonth.HasValue != r.AcceptedByGovernment.HasValue ||
                (r.ResponseMonth.HasValue && (r.ResponseMonth < r.SubmittedMonth || string.IsNullOrWhiteSpace(r.GovernmentResponse)))))
            throw new InvalidOperationException("El estado del Consejo Científico es inconsistente.");
        _advisors.Clear(); _recommendations.Clear(); _advisors.AddRange(snapshot.Advisors); _recommendations.AddRange(snapshot.Recommendations);
    }
}
