using ASUL.Core.Constitution;
using ASUL.Core.Government;
using Xunit;
using AsulConstitution = ASUL.Core.Constitution.Constitution;

namespace ASUL.Core.Tests;

public sealed class GovernmentAndConstitutionTests
{
    [Fact]
    public void Constitution_ShouldProtectFreedomOfBelief()
    {
        var constitution = new AsulConstitution();
        Assert.True(constitution.Protects(FundamentalRight.FreedomOfBelief));
    }

    [Fact]
    public void Constitution_ShouldRejectProposalThatRestrictsProtectedRight()
    {
        var constitution = new AsulConstitution();
        var result = constitution.ReviewRestrictions([FundamentalRight.FreedomOfBelief]);
        Assert.False(result.IsConstitutional);
        Assert.Contains(FundamentalRight.FreedomOfBelief, result.RestrictedRights);
    }

    [Fact]
    public void GovernmentManager_ShouldApproveProposalThatDoesNotRestrictProtectedRights()
    {
        var manager = new GovernmentManager(new AsulConstitution());
        var proposal = manager.SubmitProposal("Más ciclovías", "Ampliar la red de movilidad activa.");
        var review = manager.ReviewProposal(proposal.Id);
        Assert.True(review.IsConstitutional);
        Assert.Equal(ProposalStatus.ConstitutionallyCleared, proposal.Status);
    }

    [Fact]
    public void Assembly_ShouldApproveWhenVotesForExceedVotesAgainst()
    {
        Guid assemblyId = Guid.NewGuid();
        Guid residentA = Guid.NewGuid();
        Guid residentB = Guid.NewGuid();
        Guid residentC = Guid.NewGuid();
        var assembly = new NeighborhoodAssembly(assemblyId, [residentA, residentB, residentC]);
        assembly.CastVote(residentA, true);
        assembly.CastVote(residentB, true);
        assembly.CastVote(residentC, false);
        AssemblyVoteResult result = assembly.GetResult();
        Assert.Equal(2, result.VotesFor);
        Assert.Equal(1, result.VotesAgainst);
        Assert.True(result.IsApproved);
    }

    [Fact]
    public void Assembly_ShouldCountExplicitAbstention()
    {
        Guid resident = Guid.NewGuid();
        var assembly = new NeighborhoodAssembly(Guid.NewGuid(), [resident]);
        assembly.CastVote(resident, null);
        Assert.Equal(1, assembly.GetResult().Abstentions);
    }

    [Fact]
    public void Assembly_ShouldRejectSecondVoteFromSameResident()
    {
        Guid resident = Guid.NewGuid();
        var assembly = new NeighborhoodAssembly(Guid.NewGuid(), [resident]);
        assembly.CastVote(resident, true);
        Assert.Throws<InvalidOperationException>(() => assembly.CastVote(resident, false));
    }
}
