namespace ASUL.Core.Technology;

public sealed record AIRegistrySnapshot(IReadOnlyList<AISystemRecord> Systems);

/// <summary>Registers AI tools only when human accountability, transparency and audit safeguards are met.</summary>
public sealed class AIRegistry
{
    private readonly List<AISystemRecord> _systems = [];
    public IReadOnlyList<AISystemRecord> Systems => _systems.AsReadOnly();

    public bool TryRegister(AISystemRecord system, out string reason)
    {
        ArgumentNullException.ThrowIfNull(system);
        if (string.IsNullOrWhiteSpace(system.Name))
        {
            reason = "El sistema necesita un nombre.";
            return false;
        }
        if (!system.HasHumanOversight)
        {
            reason = "Se requiere supervisión humana efectiva con capacidad real de anular la decisión.";
            return false;
        }
        if (system.MakesAutonomousFinalDecisions)
        {
            reason = "La IA no puede tomar por sí sola decisiones finales que afecten derechos.";
            return false;
        }
        if (system.IsHighImpact && !system.CanExplainDecisions)
        {
            reason = "Los sistemas de alto impacto deben poder explicar sus resultados.";
            return false;
        }
        if (system.IsHighImpact && (!system.ImpactAssessmentCompleted || system.ResponsiblePersonId == Guid.Empty ||
            string.IsNullOrWhiteSpace(system.PublicAuditReference)))
        {
            reason = "Los sistemas de alto impacto requieren evaluación previa, responsable humano y referencia pública de auditoría.";
            return false;
        }
        if (system.EstimatedMonthlyEnergyKwh < 0m || system.RegisteredMonth < 0 ||
            (system.IsHighImpact && (system.ResponsiblePersonId == Guid.Empty || string.IsNullOrWhiteSpace(system.DataUseDescription))))
        {
            reason = "Los sistemas de alto impacto requieren responsable identificado y descripción del uso de datos; toda estimación energética y fecha deben ser válidas.";
            return false;
        }
        if (_systems.Any(s => string.Equals(s.Name, system.Name, StringComparison.OrdinalIgnoreCase)))
        {
            reason = "Ya existe un sistema registrado con ese nombre.";
            return false;
        }

        _systems.Add(system with { Name = system.Name.Trim(), DataUseDescription = system.DataUseDescription.Trim(), PublicAuditReference = system.PublicAuditReference.Trim() });
        reason = "Sistema registrado.";
        return true;
    }

    public bool TryFind(string name, out AISystemRecord? record)
    {
        record = _systems.FirstOrDefault(s => string.Equals(s.Name, name, StringComparison.OrdinalIgnoreCase));
        return record is not null;
    }

    public AIRegistrySnapshot CreateSnapshot() => new(_systems.ToArray());
    public void Restore(AIRegistrySnapshot snapshot, Func<Guid, bool> residentExists)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(residentExists);
        if (snapshot.Systems.Any(s => string.IsNullOrWhiteSpace(s.Name) ||
            s.EstimatedMonthlyEnergyKwh < 0m || s.RegisteredMonth < 0 || !s.HasHumanOversight || s.MakesAutonomousFinalDecisions ||
            (s.IsHighImpact && (!s.CanExplainDecisions || !s.ImpactAssessmentCompleted || s.ResponsiblePersonId == Guid.Empty ||
                string.IsNullOrWhiteSpace(s.DataUseDescription) || string.IsNullOrWhiteSpace(s.PublicAuditReference))) ) ||
            snapshot.Systems.Select(s => s.Name).Distinct(StringComparer.OrdinalIgnoreCase).Count() != snapshot.Systems.Count)
            throw new InvalidOperationException("El registro de IA contiene sistemas incompletos o incumple las salvaguardas.");
        _systems.Clear(); _systems.AddRange(snapshot.Systems);
    }
}
