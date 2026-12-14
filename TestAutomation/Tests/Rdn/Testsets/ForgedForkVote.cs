using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Threading.Tasks;

using Uccs;
using Uccs.Net;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// SECURITY_REVIEW B2: a member can be accused of double-voting by anyone, without a signature. <br/>
/// Waits until a member node holds the victim member's real vote for a voting round, then hands it a second vote
/// with the victim's id, a different payload and 64 random signature bytes, the way a hostile peer would. <br/>
/// - The forged vote must be rejected, and the victim must not be marked as a forker. <br/>
/// - The victim's real vote must still count. <br/>
/// - The victim must still be a member on every node, and the network must keep confirming transactions.
/// </summary>
/// <remarks>
/// The vote is serialized and read back as on the wire, then processed inside the member's <see cref="Mcv.Lock"/>,
/// in the same lock that found the victim's real vote. Sent over TCP instead, it would race with the round's
/// confirmation and could arrive too late to say anything. If it is accepted, it is broadcast to the member's
/// graph peers just as <see cref="VotePpc"/> would do.
/// </remarks>
[TestType(TestType.Generic)]
class ForgedForkVote : RdnTest
{
	Actor alice, bob;
	List<Os> members;

	static readonly TimeSpan LivenessTimeout = TimeSpan.FromMinutes(2);
	const int MaxAttempts = 20;

	public ForgedForkVote() : base("Forged Fork Vote Test") {}

	public override void Init()
	{
		members = CreateMinimalNetwork(allMembers: true);

		alice	= CreateActor(topUp: true);
		bob		= CreateActor(topUp: true);
	}

	public override void Logic()
	{
		// The forged vote goes to U0. The victim is a generator of U1, so U0 learns of the victim's real vote only
		// from the network, like any other node would. A generator id is public (it is in every vote and in the
		// member list), so the attacker needs nothing secret to name a victim.
		Os target = members[0];
		Os victimOs = members[1];
		AutoId victim = GetNode(victimOs).Settings.Mcv.Memberships.First().GeneratorId;

		Assert(IsMember(target), $"{target.Name} is not a member, so its handling of votes would say nothing.");
		Assert(members.All(m => IsVictimMember(m, victim)), $"Victim {victim} is not a member on every node before the attack.");

		List<string> problems = [];

		// 1. Inject the forged vote while the victim's real vote sits in the target's voting round.
		Injection inj = Inject(target, victim);

		Flow.Log?.Report(this, $"Forged vote for round {inj.RoundId}: ProcessIncoming={inj.Returned}, Check={inj.CheckStatus}");

		// Two statuses matter here. CheckStatus is what Mcv.Check decided about the forged vote: Fork means it was
		// taken as proof that the victim voted twice. Returned is what ProcessIncoming answered; today it is OK
		// even when Check rejected the vote, and OK is what makes a node relay the vote to its peers (see Inject).
		// Only CheckStatus is asserted here; relaying is judged by its effect on the other nodes in step 3.
		if(inj.CheckStatus is VoteStatus.OK or VoteStatus.Fork)
			problems.Add($"{target.Name} took the forged vote as {inj.CheckStatus} (expected it to be refused, e.g. {VoteStatus.AccessDenied}).");

		if(inj.VictimMarkedForker)
			problems.Add($"{target.Name} added victim {victim} to the forkers of round {inj.RoundId} on an unsigned vote.");

		if(!inj.RealVoteKept)
			problems.Add($"{target.Name} dropped the victim's real vote from round {inj.RoundId}.");

		// 2. The network must still confirm transactions. Rounds that disagree about which votes count may fail.
		string stalled = CheckNetworkAlive();

		if(stalled != null)
			problems.Add(stalled);

		// 3. Nobody may have marked the victim as a forker or removed it from the members.
		//    The chain of harm is: Round.Forkers (one node's local suspicion)
		//      -> the node's next votes list them as Violators (Round.ProposeViolators)
		//      -> enough votes agree, so they land in Round.ConsensusViolators (Round.Summarize)
		//      -> confirming the round removes them from Round.Members (Round.Confirm).
		//    Each link is checked, so the report shows how far the attack got.
		foreach(Os m in members.Where(i => !IsStopped(i)))
		{
			Mcv mcv = GetNode(m).Mcv;

			lock(mcv.Lock)
			{
				// Null if the round has already left the node's Tail; then only the membership check below says anything.
				Round r = mcv.FindRound(inj.RoundId);

				if(r != null && r.Forkers.Contains(victim))
					problems.Add($"{m.Name} has victim {victim} in the forkers of round {inj.RoundId}.");

				// ConsensusViolators is null until the round has been summarized.
				if(r != null && r.ConsensusViolators != null && r.ConsensusViolators.Contains(victim))
					problems.Add($"{m.Name} agreed on victim {victim} as a violator in round {inj.RoundId}.");
			}

			if(!IsVictimMember(m, victim))
				problems.Add($"{m.Name} no longer has victim {victim} as a member: it was expelled on a forged vote.");
		}

		Assert(problems.Count == 0, string.Join(Environment.NewLine, problems));
	}

	/// <summary> What the target did with the forged vote, captured inside its lock right after processing it. </summary>
	/// <param name="RoundId">The round both the real and the forged vote are for.</param>
	/// <param name="Returned">ProcessIncoming's answer: OK makes a node relay the vote.</param>
	/// <param name="CheckStatus">Mcv.Check's verdict, stored in Vote.Status.</param>
	/// <param name="VictimMarkedForker">The victim is now in the round's Forkers.</param>
	/// <param name="RealVoteKept">The victim's real vote still counts (is in the round's VotesOfTry).</param>
	record Injection(int RoundId, VoteStatus Returned, VoteStatus CheckStatus, bool VictimMarkedForker, bool RealVoteKept);

	/// <summary>
	/// Keeps transactions going so members vote, and hands the target the forged vote as soon as the victim's real
	/// vote is in one of the target's unconfirmed rounds.
	/// </summary>
	Injection Inject(Os target, AutoId victim)
	{
		McvNode node = GetNode(target);
		McvPeering peering = node.Peering;
		Mcv mcv = node.Mcv;

		for(int attempt = 0; attempt < MaxAttempts; attempt++)
		{
			// Members vote only while there is something to confirm, so an idle network has no real vote to attack.
			// Each transaction makes the members vote for a few rounds; one of those votes is our chance.
			Task traffic = Task.Run(() => UtilityTransactionU2U(alice, bob, st: 1));

			while(!traffic.IsCompleted)
			{
				Injection result = null;
				Vote forged = null;

				// Finding the real vote and processing the forged one happen in one hold of the lock. Nothing else
				// on the target can touch the round in between, so the round cannot be confirmed under our feet
				// and the forged vote is sure to meet the real one.
				lock(mcv.Lock)
				{
					// An unsynchronized node only stores votes without checking them (ProcessIncoming's middle
					// branch), so the test would say nothing about Check.
					if(peering.Synchronization == Synchronization.Synchronized)
					{
						// The rounds whose votes ProcessIncoming checks right away: after the last confirmed round,
						// up to the round being voted on now. Older ones are TooOld, later ones are only stored.
						// VotesOfTry holds the votes that passed Check and count for the round's current try.
						Vote real = mcv.Tail	.Where(r => r.Id > mcv.LastConfirmedRound.Id && r.Id <= mcv.NextVotingRound.Id)
												.SelectMany(r => r.VotesOfTry)
												.FirstOrDefault(v => v.Generator == victim);

						if(real != null)
						{
							forged = OverTheWire(mcv, Forge(mcv, real));

							// The same call VotePpc.Execute makes for a vote received from a peer.
							VoteStatus returned = mcv.ProcessIncoming(forged, peering.Synchronization);
							Round r = mcv.FindRound(real.RoundId);

							// Read the outcome before releasing the lock: once released, later votes and
							// Round.ReUpdate may change these lists.
							result = new(real.RoundId, returned, forged.Status, r.Forkers.Contains(victim), r.VotesOfTry.Contains(real));
						}
					}
				}

				if(result != null)
				{
					// The rest of what VotePpc.Execute does: a vote that ProcessIncoming answered OK is relayed to
					// the node's graph peers, which run the same checks and relay it further. This is how one
					// forged vote reaches every node. Done outside mcv.Lock and under peering.Lock, in the same
					// order as VotePpc, so we cannot deadlock against the node's own threads.
					if(result.Returned == VoteStatus.OK)
						lock(peering.Lock)
							peering.Broadcast(forged);

					// Not waiting for the traffic here: if the attack stalls consensus it would never finish.
					// CheckNetworkAlive() judges that with a timeout.
					return result;
				}

				Flow.Wait(1);
			}

			traffic.GetAwaiter().GetResult(); // Rethrows if the transaction failed.
		}

		throw new Exception($"Never saw victim {victim}'s vote in an unconfirmed round of {target.Name} in {MaxAttempts} transactions, so the attack could not be tried.");
	}

	/// <summary> A vote that claims to be the victim's, for the same round and try, with a different payload and a random signature. </summary>
	static Vote Forge(Mcv mcv, Vote real)
	{
		// CreateVote gives the chain's own Vote subclass, the same type the node builds when it reads a vote from a peer.
		Vote v = mcv.CreateVote();

		// Same generator, round and try as the real vote: that is what the fork test compares.
		v.Generator						= real.Generator;
		v.RoundId						= real.RoundId;
		v.Try							= real.Try;

		// Copied so the vote is plausible in every other respect: it agrees with the real one about the chain.
		v.TargetHash					= real.TargetHash;
		v.Leavers						= real.Leavers;
		v.Violators						= real.Violators;
		v.RelatumTransferRequests		= real.RelatumTransferRequests;
		v.RelatumTransferConfirmations	= real.RelatumTransferConfirmations;
		v.OutworldResults				= real.OutworldResults;

		// One second later, so the payload and therefore the hash differ from the real vote. A fix that only
		// treats an identical vote (same hash) as a harmless duplicate would still let this one through; to pass,
		// the fix has to verify the signature.
		v.Time							= new Time(real.Time.Seconds + 1);

		// No transactions: they would have to pass the "nearest member" rule and would only add noise.
		// The algorithm byte followed by 64 random bytes: the attacker has no key, but this is the shape of a real
		// Secp256k1 signature, so the vote is well-formed in every way except that the signature is not valid.
		v.Signature						= [(byte)SignatureAlgorithm.Secp256k1, ..RandomNumberGenerator.GetBytes(64)];

		return v;
	}

	/// <summary> Writes the vote and reads it back, so the target gets it in the same shape as one that came from a peer. </summary>
	/// <remarks>
	/// <see cref="Vote.Write"/> sends only RoundId, Generator, Signature and the payload as one raw byte blob.
	/// <see cref="Vote.Read"/> reads those back and leaves the blob unparsed: Try, Time, TargetHash and the rest
	/// stay empty until <see cref="Vote.Restore"/>, which Mcv.Check calls only after the signature check.
	/// A vote built locally has all fields filled in from the start, a state no peer can send.
	/// The round trip makes sure the target sees what a real attacker's packet would give it. It is the same
	/// write-then-read that HomoPeering.Send does for a node calling itself.
	/// </remarks>
	static Vote OverTheWire(Mcv mcv, Vote v)
	{
		using var s = new MemoryStream();

		v.Write(new Writer(s, mcv.Net.Constructor));
		s.Position = 0;

		// A fresh object, as VotePpc.Read creates one; nothing cached on the forged vote (hash, payload) carries over.
		Vote received = mcv.CreateVote();
		received.Read(new Reader(s, mcv.Net.Constructor));

		return received;
	}

	/// <summary>
	/// True if the victim is in the members of the node's last confirmed round. Confirming a round is where agreed
	/// violators are removed, so this is where an expulsion shows.
	/// </summary>
	bool IsVictimMember(Os os, AutoId victim)
	{
		Mcv mcv = GetNode(os).Mcv;

		lock(mcv.Lock)
			return mcv.LastConfirmedRound.Members.Any(i => i.Generator == victim);
	}

	/// <summary> Pushes a legitimate transaction through. Returns null if it was confirmed, or why the network failed. </summary>
	string CheckNetworkAlive()
	{
		Task legit = Task.Run(() => UtilityTransactionU2U(alice, bob, st: 1));
		DateTime deadline = DateTime.UtcNow + LivenessTimeout;

		while(true)
		{
			List<string> stopped = members.Where(IsStopped).Select(i => i.Name).ToList();

			if(stopped.Count > 0)
			{
				Flow.Abort(); // Lets the legitimate transaction's wait loop end.
				return $"Member(s) {string.Join(", ", stopped)} shut down after the forged vote.";
			}

			if(legit.IsCompleted)
			{
				legit.GetAwaiter().GetResult(); // Rethrows if the transaction failed.
				return null;
			}

			if(DateTime.UtcNow > deadline)
			{
				Flow.Abort();
				return $"The network confirmed no transaction within {LivenessTimeout} after the forged vote.";
			}

			Flow.Wait(100);
		}
	}

	bool IsStopped(Os os)
	{
		McvNode node = GetNode(os);

		return !McvPeering.All.Contains(node.Peering) || File.Exists(Path.Join(node.Profile, "Abort." + Cli.FailureExt));
	}
}
