using System.Collections.ObjectModel;

namespace ASUL.Core.Needs;

/// <summary>Validated, replaceable set of monthly reference costs for basic needs.</summary>
public sealed class BasicBasketCatalog
{
    private readonly IReadOnlyList<NeedBasketDefinition> _definitions;

    public IReadOnlyList<NeedBasketDefinition> Definitions => _definitions;

    public BasicBasketCatalog(IEnumerable<NeedBasketDefinition> definitions)
    {
        ArgumentNullException.ThrowIfNull(definitions);
        NeedBasketDefinition[] items = definitions.ToArray();
        if (items.Any(item => item is null))
            throw new ArgumentException("El catálogo no puede contener definiciones nulas.", nameof(definitions));
        Validate(items);
        _definitions = new ReadOnlyCollection<NeedBasketDefinition>(items
            .OrderBy(item => item.Priority)
            .ThenBy(item => item.Type)
            .ToArray());
    }

    public static BasicBasketCatalog CreateDefault() => new(
    [
        new(BasicNeedType.Food, "Alimentación", 2100m, 1500m, 1),
        new(BasicNeedType.Water, "Agua potable", 180m, 120m, 2),
        new(BasicNeedType.Housing, "Vivienda", 1800m, 900m, 3),
        new(BasicNeedType.Energy, "Energía doméstica", 400m, 200m, 4),
        new(BasicNeedType.Healthcare, "Salud", 350m, 250m, 5),
        new(BasicNeedType.Education, "Educación", 250m, 450m, 6),
        new(BasicNeedType.Transport, "Transporte", 400m, 180m, 7)
    ]);

    public decimal GetMonthlyCost(int age)
    {
        if (age is < 0 or > 120)
            throw new ArgumentOutOfRangeException(nameof(age));

        return Definitions.Sum(item => age < 18
            ? item.MinorMonthlyCost
            : item.AdultMonthlyCost);
    }

    private static void Validate(IReadOnlyCollection<NeedBasketDefinition> items)
    {
        if (items.Count != Enum.GetValues<BasicNeedType>().Length)
            throw new ArgumentException("El catálogo debe contener exactamente una definición por cada necesidad básica.", nameof(items));

        foreach (NeedBasketDefinition item in items)
        {
            if (!Enum.IsDefined(item.Type))
                throw new ArgumentOutOfRangeException(nameof(items), "El catálogo contiene una categoría desconocida.");
            if (string.IsNullOrWhiteSpace(item.DisplayName))
                throw new ArgumentException("Cada necesidad debe tener un nombre visible.", nameof(items));
            if (item.AdultMonthlyCost <= 0m || item.MinorMonthlyCost <= 0m)
                throw new ArgumentOutOfRangeException(nameof(items), "Los costes mensuales deben ser mayores que cero.");
            if (item.Priority <= 0)
                throw new ArgumentOutOfRangeException(nameof(items), "La prioridad debe ser mayor que cero.");
        }

        if (items.Select(item => item.Type).Distinct().Count() != items.Count)
            throw new ArgumentException("El catálogo contiene categorías repetidas.", nameof(items));
        if (items.Select(item => item.Priority).Distinct().Count() != items.Count)
            throw new ArgumentException("Cada necesidad debe tener una prioridad única.", nameof(items));
    }
}
