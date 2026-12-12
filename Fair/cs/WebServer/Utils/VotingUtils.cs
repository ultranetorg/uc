namespace Uccs.Fair;

public static class VotingUtils
{
	public static int CalculateVotesRequiredToWinPerpetualSurvey(int storePublishersCount) => storePublishersCount / 2 + (storePublishersCount & 1);

	public static int CalculateVotesRequiredToWinProposal(ApprovalRequirement approval, Store store)
	{
		return approval switch
		{
			ApprovalRequirement.AnyModerator => 1,
			ApprovalRequirement.ModeratorsMajority => store.Moderators.Count / 2 + (store.Moderators.Count & 1),
			ApprovalRequirement.AllModerators => store.Moderators.Count,
			ApprovalRequirement.PublishersMajority => store.Publishers.Count / 2 + (store.Publishers.Count & 1),
			_ => -1
		};
	}
}
