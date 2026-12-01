using ASUL.Core.Constitution;
using AsulConstitution = ASUL.Core.Constitution.Constitution;

namespace ASUL.Core.Government;

public sealed class GovernmentManager
{
    private readonly AsulConstitution _constitution;
    private readonly List<GovernmentProposal> _proposals = [];
    public IReadOnlyList<GovernmentProposal> Proposals => _proposals.AsReadOnly();

    public GovernmentManager(AsulConstitution constitution)
    {
        _constitution = constitution ?? throw new ArgumentNullException(nameof(constitution));
    }

    public GovernmentProposal SubmitProposal(string title, string description, IEnumerable<FundamentalRight>? restrictedRights = null)
    {
        var proposal = new GovernmentProposal(title, description, restrictedRights);
        proposal.SetStatus(ProposalStatus.PendingReview);
        _proposals.Add(proposal);
        return proposal;
    }

    public ConstitutionalReviewResult ReviewProposal(Guid proposalId)
    {
        GovernmentProposal proposal = _proposals.FirstOrDefault(p => p.Id == proposalId)
            ?? throw new KeyNotFoundException("No se encontró la propuesta.");
        ConstitutionalReviewResult result = _constitution.ReviewRestrictions(proposal.RestrictedRights);
        proposal.SetStatus(result.IsConstitutional ? ProposalStatus.ConstitutionallyCleared : ProposalStatus.Rejected);
        return result;
    }
}
