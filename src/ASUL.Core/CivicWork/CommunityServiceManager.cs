using ASUL.Core.Population;

namespace ASUL.Core.CivicWork;

public enum CommunityTaskType { Care, Repair, UrbanGardens, CityMaintenance, Training, Other }
public sealed record CommunityServiceParticipation(Guid CitizenId, string ChosenTask, CommunityTaskType TaskType, int WeeklyHours, bool IsExempt, string ExemptionReason);
public sealed record CommunityServiceMonth(Guid CitizenId, int Period, int HoursCompleted, bool ParticipationBenefitsActive);
public sealed record CommunityServiceSnapshot(IReadOnlyList<CommunityServiceParticipation> Participants, IReadOnlyList<CommunityServiceMonth> MonthlyRecords);

/// <summary>Tracks unpaid community contribution without withholding fundamental rights or basic income.</summary>
public sealed class CommunityServiceManager
{
    private readonly Dictionary<Guid, CommunityServiceParticipation> _participants = [];
    private readonly List<CommunityServiceMonth> _records = [];
    public IReadOnlyList<CommunityServiceParticipation> Participants => _participants.Values.OrderBy(p => p.CitizenId).ToArray();
    public IReadOnlyList<CommunityServiceMonth> MonthlyRecords => _records.AsReadOnly();

    public CommunityServiceParticipation Register(Citizen citizen, string chosenTask, CommunityTaskType taskType, int weeklyHours)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        if (string.IsNullOrWhiteSpace(chosenTask)) throw new ArgumentException("La tarea elegida es obligatoria.", nameof(chosenTask));
        if (!Enum.IsDefined(taskType)) throw new ArgumentOutOfRangeException(nameof(taskType));
        if (weeklyHours is < 10 or > 20) throw new ArgumentOutOfRangeException(nameof(weeklyHours), "La jornada comunitaria debe estar entre 10 y 20 horas por semana.");
        bool exempt = IsExempt(citizen, out string reason);
        if (exempt) throw new InvalidOperationException($"La persona está exenta: {reason}");
        if (citizen.EmployerOrganizationId.HasValue) throw new InvalidOperationException("El servicio comunitario está dirigido a personas sin empleo remunerado.");
        var participation = new CommunityServiceParticipation(citizen.Id, chosenTask.Trim(), taskType, weeklyHours, false, string.Empty);
        _participants[citizen.Id] = participation;
        return participation;
    }

    public bool Remove(Guid citizenId) => _participants.Remove(citizenId);

    public CommunityServiceMonth RecordMonth(Citizen citizen, int period, int hoursCompleted)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        if (period < 1) throw new ArgumentOutOfRangeException(nameof(period));
        if (hoursCompleted < 0 || hoursCompleted > 100) throw new ArgumentOutOfRangeException(nameof(hoursCompleted));
        CommunityServiceMonth? existing = _records.FirstOrDefault(r => r.CitizenId == citizen.Id && r.Period == period);
        if (existing is not null) throw new InvalidOperationException("El servicio comunitario ya se registró para este periodo.");
        bool exempt = IsExempt(citizen, out _);
        bool hasParticipation = _participants.TryGetValue(citizen.Id, out CommunityServiceParticipation? participation);
        int targetHours = hasParticipation ? (int)Math.Ceiling(participation!.WeeklyHours * 52m / 12m) : 0;
        bool benefits = exempt || (hasParticipation && hoursCompleted >= targetHours);
        var record = new CommunityServiceMonth(citizen.Id, period, hoursCompleted, benefits);
        _records.Add(record);
        return record;
    }

    public bool HasParticipationBenefits(Guid citizenId, int period) =>
        _records.LastOrDefault(r => r.CitizenId == citizenId && r.Period == period)?.ParticipationBenefitsActive ?? false;

    public static bool IsExempt(Citizen citizen, out string reason)
    {
        ArgumentNullException.ThrowIfNull(citizen);
        if (citizen.Age < 18) { reason = "menor de edad"; return true; }
        if (citizen.IsStudent) { reason = "estudiante"; return true; }
        if (citizen.HasCareResponsibilities) { reason = "responsabilidades de cuidado"; return true; }
        if (citizen.HasDisability) { reason = "discapacidad"; return true; }
        if (citizen.IsIll) { reason = "enfermedad"; return true; }
        reason = string.Empty; return false;
    }

    public CommunityServiceSnapshot CreateSnapshot() => new(Participants, _records.ToArray());
    public void Restore(CommunityServiceSnapshot snapshot, PopulationManager population)
    {
        ArgumentNullException.ThrowIfNull(snapshot); ArgumentNullException.ThrowIfNull(population);
        _participants.Clear(); _records.Clear();
        foreach (CommunityServiceParticipation item in snapshot.Participants)
        {
            if (population.FindCitizen(item.CitizenId) is null || item.WeeklyHours is < 10 or > 20 || item.IsExempt)
                throw new InvalidOperationException("El guardado contiene una participación comunitaria inválida.");
            if (!_participants.TryAdd(item.CitizenId, item)) throw new InvalidOperationException("La persona aparece dos veces en el registro comunitario.");
        }
        foreach (CommunityServiceMonth item in snapshot.MonthlyRecords)
        {
            // Monthly records are historical and may outlive a resident who later leaves Asul.
            if (item.CitizenId == Guid.Empty || item.Period < 1 || item.HoursCompleted < 0 || item.HoursCompleted > 100)
                throw new InvalidOperationException("El historial de servicio comunitario contiene datos inválidos.");
            if (_records.Any(r => r.CitizenId == item.CitizenId && r.Period == item.Period)) throw new InvalidOperationException("El historial comunitario contiene periodos duplicados.");
            _records.Add(item);
        }
    }
}
