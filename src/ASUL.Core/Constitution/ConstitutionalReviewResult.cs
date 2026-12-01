namespace ASUL.Core.Constitution;

public sealed record ConstitutionalReviewResult(
    bool IsConstitutional,
    IReadOnlyList<FundamentalRight> RestrictedRights,
    string Explanation);
