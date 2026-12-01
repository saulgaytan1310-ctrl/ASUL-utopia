namespace ASUL.Core.Technology;

public sealed record AISystemRecord(
    string Name,
    bool IsHighImpact,
    bool HasHumanOversight,
    bool CanExplainDecisions,
    bool MakesAutonomousFinalDecisions)
{
    public Guid ResponsiblePersonId { get; init; }
    public string PublicAuditReference { get; init; } = string.Empty;
    public string DataUseDescription { get; init; } = string.Empty;
    public decimal EstimatedMonthlyEnergyKwh { get; init; }
    public int RegisteredMonth { get; init; }
    public bool ImpactAssessmentCompleted { get; init; }
}
