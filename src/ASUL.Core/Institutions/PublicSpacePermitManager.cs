namespace ASUL.Core.Institutions;

public enum PublicSpacePermitStatus { Pending, Approved, ApprovedBySilence, Denied, Appealed, Overturned, Closed }
public sealed record PublicSpacePermit(Guid Id, Guid NeighborhoodId, string Organizer, string ActivityDescription,
    string Place, int SubmittedDay, int RequestedDay, decimal EmergencyLaneWidthMeters,
    bool EmergencyLaneWillRemainClear, bool PlacesObstaclesOnCurvesOrIntersections,
    PublicSpacePermitStatus Status, string? DecisionRationale, int? DecisionDay,
    string? AlternativeDescription, bool IsAppealed, string? AppealDecision, int? AppealDay);
public sealed record PublicSpacePermitSnapshot(IReadOnlyList<PublicSpacePermit> Permits, IReadOnlyList<int> HolidayDays);

/// <summary>Content-neutral public-space permits with a permanently clear 3 m emergency lane and 10-business-day silence rule.</summary>
public sealed class PublicSpacePermitManager
{
    public const decimal MinimumEmergencyLaneWidthMeters = 3m;
    public const int ResponseDeadlineBusinessDays = 10;
    private readonly List<PublicSpacePermit> _permits = [];
    private readonly HashSet<int> _holidays = [];
    public IReadOnlyList<PublicSpacePermit> Permits => _permits.AsReadOnly();
    public IReadOnlySet<int> HolidayDays => _holidays.ToHashSet();

    public void RegisterHoliday(int simulationDay)
    {
        if (simulationDay < 0) throw new ArgumentOutOfRangeException(nameof(simulationDay));
        _holidays.Add(simulationDay);
    }

    public PublicSpacePermit Submit(Guid neighborhoodId, string organizer, string activityDescription, string place,
        int submittedDay, int requestedDay, decimal emergencyLaneWidthMeters, bool emergencyLaneWillRemainClear,
        bool placesObstaclesOnCurvesOrIntersections)
    {
        if (neighborhoodId == Guid.Empty || string.IsNullOrWhiteSpace(organizer) || string.IsNullOrWhiteSpace(activityDescription) ||
            string.IsNullOrWhiteSpace(place) || submittedDay < 0 || requestedDay < submittedDay ||
            emergencyLaneWidthMeters <= 0m)
            throw new ArgumentException("La solicitud necesita organización, actividad, lugar y fechas válidas.");
        var permit = new PublicSpacePermit(Guid.NewGuid(), neighborhoodId, organizer.Trim(), activityDescription.Trim(), place.Trim(),
            submittedDay, requestedDay, emergencyLaneWidthMeters, emergencyLaneWillRemainClear,
            placesObstaclesOnCurvesOrIntersections, PublicSpacePermitStatus.Pending, null, null, null, false, null, null);
        _permits.Add(permit);
        return permit;
    }

    public PublicSpacePermit Resolve(Guid permitId, bool approved, string rationale, int currentDay,
        bool concreteSafetyRisk, bool alternativesOffered, string? alternativeDescription = null,
        bool decisionBasedOnActivityContent = false)
    {
        if (string.IsNullOrWhiteSpace(rationale) || currentDay < 0)
            throw new ArgumentException("La resolución debe tener una fecha y justificación pública.");
        int index = FindIndex(permitId);
        PublicSpacePermit permit = _permits[index];
        if (permit.Status != PublicSpacePermitStatus.Pending) throw new InvalidOperationException("La solicitud ya fue resuelta.");
        if (currentDay < permit.SubmittedDay) throw new ArgumentOutOfRangeException(nameof(currentDay));
        if (!approved)
        {
            if (decisionBasedOnActivityContent)
                throw new InvalidOperationException("No se puede negar un permiso por contenido religioso, cultural o ideológico.");
            if (!concreteSafetyRisk)
                throw new InvalidOperationException("La negativa debe acreditar un riesgo concreto para la seguridad o el espacio.");
            if (!alternativesOffered || string.IsNullOrWhiteSpace(alternativeDescription))
                throw new InvalidOperationException("Antes de negar deben ofrecerse alternativas razonables de horario, lugar o condiciones.");
        }
        else
        {
            ValidateSafetyConditions(permit);
        }
        _permits[index] = permit with { Status = approved ? PublicSpacePermitStatus.Approved : PublicSpacePermitStatus.Denied,
            DecisionRationale = rationale.Trim(), DecisionDay = currentDay,
            AlternativeDescription = alternativesOffered ? alternativeDescription?.Trim() : null };
        return _permits[index];
    }

    public IReadOnlyList<PublicSpacePermit> ProcessExpiredRequests(int currentDay)
    {
        if (currentDay < 0) throw new ArgumentOutOfRangeException(nameof(currentDay));
        var changed = new List<PublicSpacePermit>();
        for (int i = 0; i < _permits.Count; i++)
        {
            PublicSpacePermit permit = _permits[i];
            if (permit.Status != PublicSpacePermitStatus.Pending || BusinessDaysElapsed(permit.SubmittedDay, currentDay) < ResponseDeadlineBusinessDays)
                continue;
            if (permit.RequestedDay < currentDay)
            {
                _permits[i] = permit with { Status = PublicSpacePermitStatus.Denied,
                    DecisionRationale = "La actividad solicitada ya pasó sin respuesta dentro del plazo.", DecisionDay = currentDay };
            }
            else if (permit.EmergencyLaneWidthMeters >= MinimumEmergencyLaneWidthMeters &&
                permit.EmergencyLaneWillRemainClear && !permit.PlacesObstaclesOnCurvesOrIntersections)
            {
                _permits[i] = permit with { Status = PublicSpacePermitStatus.ApprovedBySilence,
                    DecisionRationale = "Permiso otorgado por silencio administrativo al vencer diez días hábiles, sujeto a mantener libre el carril de emergencia y no instalar obstáculos en curvas o intersecciones.",
                    DecisionDay = currentDay };
            }
            else
            {
                _permits[i] = permit with { Status = PublicSpacePermitStatus.Denied,
                    DecisionRationale = "La solicitud no acredita las condiciones mínimas de seguridad vial: carril de emergencia de tres metros, libre y sin obstáculos en curvas o intersecciones.",
                    DecisionDay = currentDay };
            }
            changed.Add(_permits[i]);
        }
        return changed;
    }

    public PublicSpacePermit FileAppeal(Guid permitId, int currentDay)
    {
        int index = FindIndex(permitId);
        PublicSpacePermit permit = _permits[index];
        if (permit.Status != PublicSpacePermitStatus.Denied || currentDay < permit.DecisionDay)
            throw new InvalidOperationException("Solo una negativa puede apelarse después de ser notificada.");
        _permits[index] = permit with { Status = PublicSpacePermitStatus.Appealed, IsAppealed = true, AppealDay = currentDay };
        return _permits[index];
    }

    public PublicSpacePermit ResolveAppeal(Guid permitId, bool upholdDenial, Guid judgeId, string rationale, int currentDay)
    {
        if (judgeId == Guid.Empty || string.IsNullOrWhiteSpace(rationale)) throw new ArgumentException("La apelación requiere juez y motivación.");
        int index = FindIndex(permitId);
        PublicSpacePermit permit = _permits[index];
        if (permit.Status != PublicSpacePermitStatus.Appealed || currentDay < permit.AppealDay)
            throw new InvalidOperationException("No existe una apelación pendiente.");
        if (!upholdDenial) ValidateSafetyConditions(permit);
        _permits[index] = permit with { Status = upholdDenial ? PublicSpacePermitStatus.Closed : PublicSpacePermitStatus.Overturned,
            AppealDecision = $"Juez {judgeId:D}: {rationale.Trim()}", AppealDay = currentDay };
        return _permits[index];
    }

    /// <summary>On an emergency alert, clear the emergency corridor immediately for the affected permit location.</summary>
    public PublicSpacePermit NotifyEmergency(Guid permitId, int currentDay)
    {
        int index = FindIndex(permitId);
        PublicSpacePermit permit = _permits[index];
        if (currentDay < permit.SubmittedDay)
            throw new ArgumentOutOfRangeException(nameof(currentDay));
        _permits[index] = permit with { EmergencyLaneWillRemainClear = true,
            DecisionRationale = (permit.DecisionRationale ?? "") + " Carril liberado al notificarse una emergencia." };
        return _permits[index];
    }

    public int BusinessDaysElapsed(int fromDay, int toDay)
    {
        if (fromDay < 0 || toDay < fromDay) throw new ArgumentOutOfRangeException(nameof(toDay));
        int count = 0;
        for (int day = fromDay + 1; day <= toDay; day++)
            if (day % 7 < 5 && !_holidays.Contains(day)) count++;
        return count;
    }

    private static void ValidateSafetyConditions(PublicSpacePermit permit)
    {
        if (permit.EmergencyLaneWidthMeters < MinimumEmergencyLaneWidthMeters || !permit.EmergencyLaneWillRemainClear || permit.PlacesObstaclesOnCurvesOrIntersections)
            throw new InvalidOperationException("No se puede aprobar mientras el carril de emergencia de tres metros no esté libre o existan obstáculos en curvas o intersecciones.");
    }

    private int FindIndex(Guid id)
    {
        int index = _permits.FindIndex(p => p.Id == id);
        return index >= 0 ? index : throw new KeyNotFoundException("No se encontró la solicitud de espacio público.");
    }

    public PublicSpacePermitSnapshot CreateSnapshot() => new(_permits.ToArray(), _holidays.Order().ToArray());
    public void Restore(PublicSpacePermitSnapshot snapshot)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        if (snapshot.HolidayDays.Any(d => d < 0) || snapshot.HolidayDays.Distinct().Count() != snapshot.HolidayDays.Count ||
            snapshot.Permits.Any(p => p.Id == Guid.Empty || p.NeighborhoodId == Guid.Empty || p.SubmittedDay < 0 || p.RequestedDay < p.SubmittedDay ||
                p.EmergencyLaneWidthMeters <= 0m || (p.Status == PublicSpacePermitStatus.Pending && p.DecisionDay.HasValue) ||
                (p.Status != PublicSpacePermitStatus.Pending && !p.DecisionDay.HasValue) || p.IsAppealed != p.AppealDay.HasValue))
            throw new InvalidOperationException("Las solicitudes de espacio público contienen datos inválidos.");
        _permits.Clear(); _holidays.Clear(); _permits.AddRange(snapshot.Permits); _holidays.UnionWith(snapshot.HolidayDays);
    }
}
