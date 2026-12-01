namespace ASUL.Core.Constitution;

/// <summary>Fundamental rights are hard constraints in the model, not configurable policy sliders.</summary>
public sealed class Constitution
{
    private readonly HashSet<FundamentalRight> _protectedRights = Enum.GetValues<FundamentalRight>().ToHashSet();
    public IReadOnlySet<FundamentalRight> ProtectedRights => _protectedRights.ToHashSet();

    public bool Protects(FundamentalRight right) => _protectedRights.Contains(right);

    public ConstitutionalReviewResult ReviewRestrictions(IEnumerable<FundamentalRight> restrictedRights)
    {
        ArgumentNullException.ThrowIfNull(restrictedRights);
        FundamentalRight[] restricted = restrictedRights.Distinct().Where(_protectedRights.Contains).ToArray();
        return restricted.Length == 0
            ? new ConstitutionalReviewResult(true, Array.Empty<FundamentalRight>(), "La propuesta no restringe derechos fundamentales protegidos.")
            : new ConstitutionalReviewResult(false, restricted, "La propuesta contradice derechos fundamentales de la Constitución de Asul.");
    }
}
