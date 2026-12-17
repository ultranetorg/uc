using System;
using System.Collections.Generic;
using System.Linq;

using Uccs.Net;
using Uccs.Fair;

namespace TestAutomation.Tests.Fair;

/// <summary>
/// Store moderation reward tests. <br/>
/// A store sets one reward for all its authors, and an author pays it to the store each time a moderator publishes
/// their publication. An author can limit how much a store may take from them. <br/>
/// A moderator and an author, on separate nodes. The author has two publications waiting in the store. <br/>
/// - Control: a positive reward moves exactly that much spacetime from the author to the store. <br/>
/// - Negative reward, which would make the store pay the author, is refused and the store's reward stays as it was. <br/>
/// - A payment limit below the reward: publishing fails, no balance changes, and the author stays listed once. <br/>
/// All cases run; failures are reported together.
/// </summary>
[TestType(TestType.Generic)]
class ModerationReward : FairTest
{
	const long Reward	= 100;
	const long Limit	= 50;

	Actor mod, author;
	AutoId storeId, category, authorId;
	AutoId[] publications = new AutoId[2];

	public ModerationReward() : base("Moderation Reward Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		mod			= CreateActor(topUp: true);
		storeId		= CreateStore(mod, "Store", 1, topUp: true);
		category	= CreateStoreCategory(storeId, [mod], "Soft");

		author		= CreateActor(topUp: true);
		authorId	= CreateAuthor(author, "Author", 1, topUp: true);

		// Two publications in the store, created but not published yet: the control and the limit case publish one each.
		for(int i = 0; i < publications.Length; i++)
		{
			AutoId product = CreateProduct(author.Os, authorId, author.User.Name, $"Product{i}");
			Propose(author.Os, storeId, authorId, new PublicationCreation { Product = product }, author.User.Name, Uccs.Fair.Role.Candidate);
			Vote(storeId, [mod], Uccs.Fair.Role.Moderator);
			publications[i] = McvFind<Product>(product).Publications[0];
		}
	}

	public override void Logic()
	{
		Control(); // Throws: without a working path the other cases mean nothing. Leaves the reward set.

		List<string> failures = [];

		foreach(var (name, test) in new (string, Action)[] { ("Negative reward", NegativeReward), ("Payment limit", PaymentLimit) })
		{
			try
			{
				test();
			}
			catch(Exception ex) when(ex is not OperationCanceledException)
			{
				failures.Add($"{name}: {ex.Message}");
			}
		}

		Assert(failures.Count == 0, string.Join(Environment.NewLine, failures));
	}

	/// <summary> The author pays the reward to the store when the moderator publishes. </summary>
	void Control()
	{
		string error = SetReward(Reward);
		Assert(error == null, $"Setting a reward of {Reward} failed: {error}");
		Assert(CurrentReward() == Reward, $"The store's reward is {CurrentReward()} after setting it to {Reward}.");

		var (authorBefore, storeBefore) = Balances();
		TransactionApe t = Publish(publications[0]);
		var (authorAfter, storeAfter) = Balances();

		Assert(t.Status == TransactionStatus.Confirmed, $"Control publish failed: {t.Error}");
		Assert(authorAfter - authorBefore == -Reward, $"Author's spacetime changed by {authorAfter - authorBefore} on publish, expected {-Reward}.");
		Assert(storeAfter - storeBefore == Reward, $"Store's spacetime changed by {storeAfter - storeBefore} on publish, expected {Reward}.");
	}

	void NegativeReward()
	{
		string error = SetReward(-Reward);

		Assert(error != null && CurrentReward() == Reward, $"A store set its reward to {-Reward}: {error ?? "confirmed"}, the reward is now {CurrentReward()}.");
	}

	/// <summary> The author allows the store to take less than the reward, so the moderator must not be able to publish. </summary>
	void PaymentLimit()
	{
		List<string> problems = [];

		var limits = new PublisherLimitsUpdation
					 {
						Author			= authorId,
						Store			= storeId,
						PaymentLimits	= [new AssetAmount(Asset.Spacetime, Limit)],
						SpacetimeLimit	= Publisher.Unlimit
					 };

		TransactionApe t = TransactUntilSettled(author.Os, [limits], author.User.Name);
		Assert(t.Status == TransactionStatus.Confirmed, $"Setting a payment limit of {Limit} failed: {t.Error}");

		int entries = McvFind<Store>(storeId).Publishers.Count(i => i.Author == authorId);

		if(entries != 1)
			problems.Add($"The author is listed {entries} times among the store's publishers after setting a payment limit.");

		var (authorBefore, storeBefore) = Balances();
		t = Publish(publications[1]);
		var (authorAfter, storeAfter) = Balances();

		if(t.Status == TransactionStatus.Confirmed || authorAfter != authorBefore || storeAfter != storeBefore)
			problems.Add($"Publishing with a reward of {Reward} and a payment limit of {Limit} ended as {t.Status}. Author: {authorBefore} -> {authorAfter}. Store: {storeBefore} -> {storeAfter}.");

		Assert(problems.Count == 0, string.Join(" ", problems));
	}

	/// <summary> The moderator sets the store's reward. Returns the error, or null if it was confirmed. </summary>
	string SetReward(long amount)
	{
		string error;

		try
		{
			TransactionApe t = ProposeAsModerator(new StoreModerationReward { Rewards = [new AssetAmount(Asset.Spacetime, amount)] });
			error = t.Status == TransactionStatus.Confirmed ? null : $"{t.Status} {t.Error}";
		}
		catch(Exception ex) when(ex is not OperationCanceledException)
		{
			error = ex.Message; // The moderator's own node refused to send it.
		}

		Flow.Log?.Report(this, $"Set reward {amount}: {error ?? "confirmed"}");
		return error;
	}

	TransactionApe Publish(AutoId publication)
	{
		TransactionApe t = ProposeAsModerator(new PublicationPublish { Publication = publication, Category = category });
		Flow.Log?.Report(this, $"Publish {publication}: {t.Status} {t.Error}");
		return t;
	}

	/// <summary> The store has one moderator, so their proposal is approved and executed at once. </summary>
	TransactionApe ProposeAsModerator(VotableOperation operation)
	{
		return TransactUntilSettled(mod.Os, [new ProposalCreation(storeId, mod.User.Id, Uccs.Fair.Role.Moderator, operation)], mod.User.Name);
	}

	long CurrentReward() => (long)(McvFind<Store>(storeId).ModerationFee.FirstOrDefault(i => i.Name == Asset.Spacetime)?.Amount ?? 0);

	(long author, long store) Balances() => (GetSpacetime(McvFind<Author>(authorId)), GetSpacetime(McvFind<Store>(storeId)));
}
