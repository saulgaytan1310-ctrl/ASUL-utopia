namespace ASUL.Core.Competition;

public enum CompetitionCaseStatus { UnderInvestigation, Confirmed, Dismissed, Sanctioned, Closed }
public sealed record CompetitionCase(Guid Id, string CompanyName, string Market, bool IsCollusionAlleged, decimal ReasonableUnitPrice,
    decimal ChargedUnitPrice, decimal AffectedSales, bool IsFirstSelfReporter, bool Cooperates, int PreviousViolations,
    CompetitionCaseStatus Status, decimal Fine, bool SectorLicenseSuspended, int OpenedMonth, string EvidenceSummary);
public sealed record MergerReview(string Buyer, string Acquired, decimal CombinedMarketShare, decimal MinimumCompetitionShareAfterMerger,
    bool Approved, string Rationale, int ReviewedMonth);
public sealed record CompetitionManagerSnapshot(IReadOnlyList<CompetitionCase> Cases, IReadOnlyList<MergerReview> MergerReviews);

/// <summary>Applies Asul's 17% maximum fine and cooperation-based leniency rules.</summary>
public sealed class CompetitionManager
{
    private readonly List<CompetitionCase> _cases = [];
    private readonly List<MergerReview> _mergers = [];
    public IReadOnlyList<CompetitionCase> Cases => _cases.AsReadOnly();
    public IReadOnlyList<MergerReview> MergerReviews => _mergers.AsReadOnly();

    public CompetitionCase OpenCase(string companyName, string market, decimal reasonableUnitPrice, decimal chargedUnitPrice,
        decimal affectedSales, bool collusionAlleged, bool firstSelfReporter, bool cooperates, int previousViolations, int month, string evidenceSummary)
    {
        if (string.IsNullOrWhiteSpace(companyName) || string.IsNullOrWhiteSpace(market)) throw new ArgumentException("La empresa y el mercado son obligatorios.");
        if (reasonableUnitPrice <= 0m || chargedUnitPrice <= 0m || affectedSales < 0m || previousViolations < 0 || month < 0)
            throw new ArgumentOutOfRangeException(nameof(reasonableUnitPrice));
        if (string.IsNullOrWhiteSpace(evidenceSummary)) throw new ArgumentException("La evidencia debe describirse.", nameof(evidenceSummary));
        var item = new CompetitionCase(Guid.NewGuid(), companyName.Trim(), market.Trim(), collusionAlleged,
            reasonableUnitPrice, chargedUnitPrice, affectedSales, firstSelfReporter, cooperates, previousViolations,
            CompetitionCaseStatus.UnderInvestigation, 0m, false, month, evidenceSummary.Trim());
        _cases.Add(item); return item;
    }

    public CompetitionCase Resolve(Guid caseId, bool violationProven, decimal severityFactor)
    {
        if (!double.IsFinite((double)severityFactor) || severityFactor is < 0m or > 1m) throw new ArgumentOutOfRangeException(nameof(severityFactor));
        int index = _cases.FindIndex(c => c.Id == caseId);
        if (index < 0) throw new KeyNotFoundException("No se encontró el expediente de competencia.");
        CompetitionCase item = _cases[index];
        if (item.Status != CompetitionCaseStatus.UnderInvestigation) throw new InvalidOperationException("El expediente ya fue resuelto.");
        if (!violationProven)
        {
            _cases[index] = item with { Status = CompetitionCaseStatus.Dismissed };
            return _cases[index];
        }
        decimal rate = 0.17m * severityFactor;
        decimal fine = item.IsFirstSelfReporter && item.Cooperates
            ? 0m
            : item.AffectedSales * rate * (item.Cooperates ? 0.5m : 1m);
        bool suspend = item.PreviousViolations > 0;
        _cases[index] = item with { Status = CompetitionCaseStatus.Sanctioned, Fine = fine, SectorLicenseSuspended = suspend };
        return _cases[index];
    }

    /// <summary>Requires an explicit, published post-merger competition threshold rather than hiding a political judgment in code.</summary>
    public MergerReview ReviewMerger(string buyer, string acquired, decimal combinedMarketShare,
        decimal minimumCompetitionShareAfterMerger, int month)
    {
        if (string.IsNullOrWhiteSpace(buyer) || string.IsNullOrWhiteSpace(acquired)) throw new ArgumentException("Se necesitan ambas organizaciones.");
        if (combinedMarketShare is < 0m or > 1m || minimumCompetitionShareAfterMerger is < 0m or > 1m || month < 0)
            throw new ArgumentOutOfRangeException(nameof(combinedMarketShare));
        bool approved = combinedMarketShare <= 1m - minimumCompetitionShareAfterMerger;
        var review = new MergerReview(buyer.Trim(), acquired.Trim(), combinedMarketShare,
            minimumCompetitionShareAfterMerger, approved,
            approved ? "La concentración respeta el umbral de competencia publicado." : "La fusión dejaría una cuota insuficiente para la competencia restante.", month);
        _mergers.Add(review); return review;
    }

    public CompetitionManagerSnapshot CreateSnapshot() => new(_cases.ToArray(), _mergers.ToArray());
    public void Restore(CompetitionManagerSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot); _cases.Clear(); _mergers.Clear();
        foreach (CompetitionCase item in snapshot.Cases)
        {
            if (item.Id == Guid.Empty || item.AffectedSales < 0m || item.Fine < 0m || item.Fine > item.AffectedSales * 0.17m)
                throw new InvalidOperationException("El guardado contiene una sanción de competencia inválida.");
        }
        foreach (MergerReview item in snapshot.MergerReviews)
            if (item.CombinedMarketShare is < 0m or > 1m || item.MinimumCompetitionShareAfterMerger is < 0m or > 1m)
                throw new InvalidOperationException("El guardado contiene una revisión de fusión inválida.");
        _cases.AddRange(snapshot.Cases); _mergers.AddRange(snapshot.MergerReviews);
    }
}
