using ASUL.Core.Constitution;

namespace ASUL.Core.Government;

public enum ProposalStatus { Draft, PendingReview, ConstitutionallyCleared, Rejected }

public sealed class GovernmentProposal
{
    private readonly HashSet<FundamentalRight> _restrictedRights;
    public Guid Id { get; }
    public string Title { get; }
    public string Description { get; }
    public IReadOnlySet<FundamentalRight> RestrictedRights => _restrictedRights.ToHashSet();
    public ProposalStatus Status { get; private set; }

    public GovernmentProposal(string title, string description, IEnumerable<FundamentalRight>? restrictedRights = null)
    {
        if (string.IsNullOrWhiteSpace(title))
            throw new ArgumentException("El título es obligatorio.", nameof(title));
        if (string.IsNullOrWhiteSpace(description))
            throw new ArgumentException("La descripción es obligatoria.", nameof(description));
        Id = Guid.NewGuid();
        Title = title.Trim();
        Description = description.Trim();
        _restrictedRights = restrictedRights?.ToHashSet() ?? [];
        Status = ProposalStatus.Draft;
    }

    public void SetStatus(ProposalStatus status) => Status = status;
}
