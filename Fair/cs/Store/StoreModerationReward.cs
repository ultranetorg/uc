namespace Uccs.Fair;

public class StoreModerationReward : VotableOperation
{
	public AssetAmount[] Rewards { get; set; }

	public override string Explanation => $"{Store}, {Rewards}";

	public StoreModerationReward()
	{
	}

	public override bool IsValid(McvNet net)
	{
		return Rewards.Any() && Rewards.All(i => i.Amount >= 0);
	}

	public override bool Overlaps(VotableOperation other)
	{
		return other is StoreModerationReward;
	}

	public override bool ValidateProposal(FairExecution execution, ref string error)
	{
		error = null;
		return true;
	}

	public override void Read(Reader reader)
	{
		Rewards = reader.ReadArray<AssetAmount>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Rewards);
	}

	public override void Execute(FairExecution execution)
	{
		Store.ModerationFee = Rewards;
	}
}
