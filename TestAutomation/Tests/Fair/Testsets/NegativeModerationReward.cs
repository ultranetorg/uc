using System;
using System.Collections.Generic;

using Uccs.Net;
using Uccs.Fair;

namespace TestAutomation.Tests.Fair;

/// <summary>
/// Author moderation reward tests. <br/>
/// A store moderator and an attacking author, on separate nodes. The attacker has two publications waiting in the store.
/// Each case has the moderator publish one of them, which moves the author's moderation reward from the author to the store. <br/>
/// - Control: a positive reward moves exactly that much energy from the author to the store, so the path itself works. <br/>
/// - Negative reward (-1,000,000, far more than the store holds) is rejected. If it is accepted anyway, publishing must not
///   move energy from the store to the author, and must not leave the store with a negative balance. <br/>
/// Every problem found in the negative case is reported together.
/// </summary>
[TestType(TestType.Generic)]
class NegativeModerationReward : FairTest
{
	const long ControlReward	= 100;
	const long MintAttempt		= -1_000_000;

	Actor mod, attacker;
	AutoId storeId, category, authorId;
	AutoId[] publications = new AutoId[2];

	public NegativeModerationReward() : base("Negative Moderation Reward Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		mod			= CreateActor(topUp: true);
		storeId		= CreateStore(mod, "Store", 1, topUp: true);
		category	= CreateStoreCategory(storeId, [mod], "Soft");

		attacker	= CreateActor(topUp: true);
		authorId	= CreateAuthor(attacker, "Attacker", 1, topUp: true);

		// Two publications in the store, created but not published yet: each case publishes one.
		for(int i = 0; i < publications.Length; i++)
		{
			AutoId product = CreateProduct(attacker.Os, authorId, attacker.User.Name, $"Product{i}");
			Propose(attacker.Os, storeId, authorId, new PublicationCreation { Product = product }, attacker.User.Name, Uccs.Fair.Role.Candidate);
			Vote(storeId, [mod], Uccs.Fair.Role.Moderator);
			publications[i] = McvFind<Product>(product).Publications[0];
		}
	}

	public override void Logic()
	{
		Control(); // Throws: without a working path the negative case means nothing.
		NegativeReward();
	}

	/// <summary> A positive reward is paid by the author to the store when the moderator publishes. </summary>
	void Control()
	{
		TransactionApe t = SetReward(ControlReward);
		Assert(t.Status == TransactionStatus.Confirmed, $"Setting moderation reward {ControlReward} failed: {t.Error}");
		Assert(McvFind<Author>(authorId).ModerationReward == ControlReward, $"Author's moderation reward is not {ControlReward} after setting it.");

		var (authorBefore, storeBefore) = Energies();
		t = Publish(publications[0]);
		var (authorAfter, storeAfter) = Energies();

		Assert(t.Status == TransactionStatus.Confirmed, $"Control publish failed: {t.Error}");
		Assert(authorAfter - authorBefore == -ControlReward, $"Author's energy changed by {authorAfter - authorBefore} on publish, expected {-ControlReward}.");
		Assert(storeAfter - storeBefore == ControlReward, $"Store's energy changed by {storeAfter - storeBefore} on publish, expected {ControlReward}.");
	}

	/// <summary> `author.Energy -= reward; store.Energy += reward` with a negative reward pays the author from the store, and only the author's balance is checked. </summary>
	void NegativeReward()
	{
		List<string> problems = [];

		TransactionApe t = SetReward(MintAttempt);
		long reward = McvFind<Author>(authorId).ModerationReward;

		if(t.Status == TransactionStatus.Confirmed || reward == MintAttempt)
			problems.Add($"Author {authorId} set its moderation reward to {MintAttempt} (transaction {t.Status}, reward now {reward}).");

		if(reward < 0)
		{
			var (authorBefore, storeBefore) = Energies();
			t = Publish(publications[1]);
			var (authorAfter, storeAfter) = Energies();

			Flow.Log?.Report(this, $"Publish with reward {reward}: {t.Status} {t.Error}. Author energy {authorBefore} -> {authorAfter}, store energy {storeBefore} -> {storeAfter}.");

			if(authorAfter > authorBefore)
				problems.Add($"Author's energy grew from {authorBefore} to {authorAfter} when the moderator published: energy was minted for the author.");

			if(storeAfter < 0)
				problems.Add($"Store's energy is {storeAfter} (was {storeBefore}): the store was charged without a balance check.");
			else if(storeAfter < storeBefore)
				problems.Add($"Store's energy fell from {storeBefore} to {storeAfter} when the moderator published: the store paid the author.");
		}

		Assert(problems.Count == 0, string.Join(Environment.NewLine, problems));
	}

	TransactionApe SetReward(long energy)
	{
		TransactionApe t = TransactUntilSettled(attacker.Os, [new AuthorModerationReward { AuthorId = authorId, Energy = energy }], attacker.User.Name);
		Flow.Log?.Report(this, $"Set moderation reward {energy}: {t.Status} {t.Error}");
		return t;
	}

	/// <summary> The only moderator proposes publishing, so the proposal is approved and executed at once. </summary>
	TransactionApe Publish(AutoId publication)
	{
		var op = new ProposalCreation(storeId, mod.User.Id, Uccs.Fair.Role.Moderator, new PublicationPublish { Publication = publication, Category = category });
		return TransactUntilSettled(mod.Os, [op], mod.User.Name);
	}

	(long author, long store) Energies() => (McvFind<Author>(authorId).Energy, McvFind<Store>(storeId).Energy);
}
