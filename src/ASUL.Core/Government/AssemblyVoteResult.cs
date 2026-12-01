namespace ASUL.Core.Government;

public sealed record AssemblyVoteResult(int VotesFor, int VotesAgainst, int Abstentions)
{
    public int TotalVotes => VotesFor + VotesAgainst + Abstentions;
    public bool IsApproved => TotalVotes > 0 && VotesFor > VotesAgainst;
}
