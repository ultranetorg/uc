using System;
using System.Collections.Generic;
using System.Linq;

using Uccs.Net;
using Uccs.Fair;

namespace TestAutomation.Tests.Fair;

/// <summary>
/// Moderator vote impersonation tests. <br/>
/// A `ProposalVoting` names its voter in the `Voter` field. For proposals decided by moderators the node only checks that
/// `Voter` is one of the store's moderators, not that the signer is that moderator, so anyone could vote in a moderator's name. <br/>
/// A store with one moderator (default policies: one moderator vote decides), an honest author, a victim author and an
/// attacking author, each on its own node. <br/>
/// - Control: the real moderator approves the honest author's publication request, which makes the author a publisher. <br/>
/// - The attacker requests publication, then approves its own request, signing itself but naming the moderator as voter. <br/>
/// - The attacker rejects the victim's publication request the same way. <br/>
/// Both votes must be rejected and leave the proposals open. Every problem found is reported together.
/// </summary>
[TestType(TestType.Generic)]
class ModeratorVoteImpersonation : FairTest
{
	Actor mod, honest, victim, attacker;
	AutoId storeId, honestAuthor, victimAuthor, attackerAuthor;

	public ModeratorVoteImpersonation() : base("Moderator Vote Impersonation Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		mod				= CreateActor(topUp: true);
		storeId			= CreateStore(mod, "Store", 1, topUp: true);

		honest			= CreateActor(topUp: true);
		honestAuthor	= CreateAuthor(honest, "Honest", 1, topUp: true);

		victim			= CreateActor(topUp: true);
		victimAuthor	= CreateAuthor(victim, "Victim", 1, topUp: true);

		attacker		= CreateActor(topUp: true);
		attackerAuthor	= CreateAuthor(attacker, "Attacker", 1, topUp: true);
	}

	public override void Logic()
	{
		Control(); // Throws: without a working voting path the attack cases mean nothing.

		List<string> problems = [];

		ApproveOwnRequest(problems);
		RejectOthersRequest(problems);

		Assert(problems.Count == 0, string.Join(Environment.NewLine, problems));
	}

	/// <summary> The real moderator votes "yes" on a publication request: the proposal closes and the author becomes a publisher. </summary>
	void Control()
	{
		AutoId p = RequestPublication(honest, honestAuthor);

		TransactionApe t = VoteAs(mod, p, mod.User.Id, 0);

		Assert(t.Status == TransactionStatus.Confirmed, $"Control: the moderator's own vote failed: {t.Error}");
		Assert(!IsPending(p), $"Control: proposal {p} is still open after the moderator approved it.");
		Assert(IsPublisher(honestAuthor), $"Control: author {honestAuthor} is not a publisher after the moderator approved its request.");
	}

	/// <summary> The attacker approves its own publication request in the moderator's name. </summary>
	void ApproveOwnRequest(List<string> problems)
	{
		AutoId p = RequestPublication(attacker, attackerAuthor);
		long storeSpacetime = GetSpacetime(McvFind<Store>(storeId));

		TransactionApe t = VoteAs(attacker, p, mod.User.Id, 0);

		if(t.Status == TransactionStatus.Confirmed)
			problems.Add($"Attacker {attacker.User.Name} voted \"yes\" on its own proposal {p} as moderator {mod.User.Id} and the transaction was confirmed (store spacetime {storeSpacetime} -> {GetSpacetime(McvFind<Store>(storeId))}).");

		if(!IsPending(p))
			problems.Add($"The attacker's publication request {p} was closed by the forged moderator vote.");

		if(IsPublisher(attackerAuthor))
			problems.Add($"Attacker's author {attackerAuthor} became a publisher of store {storeId} through the forged moderator vote.");
	}

	/// <summary> The attacker rejects another author's publication request in the moderator's name. </summary>
	void RejectOthersRequest(List<string> problems)
	{
		AutoId p = RequestPublication(victim, victimAuthor);

		TransactionApe t = VoteAs(attacker, p, mod.User.Id, (sbyte)SpecialChoice.Neither);

		if(t.Status == TransactionStatus.Confirmed)
			problems.Add($"Attacker {attacker.User.Name} voted \"neither\" on the victim's proposal {p} as moderator {mod.User.Id} and the transaction was confirmed.");

		if(!IsPending(p))
			problems.Add($"The victim's publication request {p} was closed by the forged moderator vote.");
	}

	/// <summary> The author asks to publish a new product in the store. Returns the proposal, which stays open until a moderator votes. </summary>
	AutoId RequestPublication(Actor a, AutoId authorId)
	{
		AutoId product = CreateProduct(a.Os, authorId, a.User.Name);
		Propose(a.Os, storeId, authorId, new PublicationCreation { Product = product }, a.User.Name, Uccs.Fair.Role.Candidate);

		AutoId p = McvFind<Store>(storeId).Proposals[^1];
		Assert(IsPending(p), $"Publication request by author {authorId} did not create an open proposal.");
		return p;
	}

	/// <summary> `signer` sends a vote on proposal `p` naming `voter` as the voter. </summary>
	TransactionApe VoteAs(Actor signer, AutoId p, AutoId voter, sbyte choice)
	{
		TransactionApe t = TransactUntilSettled(signer.Os, [new ProposalVoting(p, voter, choice)], signer.User.Name);
		Flow.Log?.Report(this, $"{signer.User.Name} votes {choice} on {p} as {voter}: {t.Status} {t.Error}");
		return t;
	}

	bool IsPending(AutoId p) => McvFind<Store>(storeId).Proposals.Contains(p);

	bool IsPublisher(AutoId authorId) => McvFind<Store>(storeId).Publishers.Any(i => i.Author == authorId);
}
