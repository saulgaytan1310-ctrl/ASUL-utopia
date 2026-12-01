namespace ASUL.Core.Needs;

/// <summary>
/// Reference monthly cost for one resident. Values are experimental model parameters,
/// not claims about current market prices or a legally defined minimum basket.
/// </summary>
public sealed record NeedBasketDefinition(
    BasicNeedType Type,
    string DisplayName,
    decimal AdultMonthlyCost,
    decimal MinorMonthlyCost,
    int Priority);
