namespace ASUL.Core.Needs;

/// <summary>Affordability estimate for one category; it does not represent an actual purchase.</summary>
public sealed record NeedAffordabilityLine(
    BasicNeedType Type,
    string DisplayName,
    int Priority,
    decimal RequiredCost,
    decimal AffordableAmount,
    decimal AffordabilityRatio);

/// <summary>End-of-period purchasing-power estimate for one citizen.</summary>
public sealed record CitizenNeedsAssessment(
    Guid CitizenId,
    string CitizenName,
    int Age,
    decimal AvailableCash,
    decimal TotalBasketCost,
    decimal AffordableAmount,
    decimal AffordabilityRatio,
    IReadOnlyList<NeedAffordabilityLine> Needs)
{
    public bool CanAffordCompleteBasket => AffordabilityRatio >= 1m;
}

/// <summary>Population-level affordability indicators for one simulation month.</summary>
public sealed record MonthlyNeedsReport(
    int Period,
    int AssessedCitizens,
    decimal TotalBasketCost,
    decimal TotalAvailableCash,
    decimal TotalAffordableAmount,
    decimal AverageBasketCost,
    decimal AverageAffordabilityRatio,
    int CitizensAbleToAffordBasket,
    int CitizensBelowBasket,
    IReadOnlyList<CitizenNeedsAssessment> Citizens);
