using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;

using Uccs;
using Uccs.Net;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Sends a transaction with an empty signature straight to the member nodes, the way a hostile peer would.
/// The transaction spends the victim's energy, but the victim never signed it. <br/>
/// - Every member must reject it. <br/>
/// - No member may shut down, and the network must keep confirming transactions. <br/>
/// - The victim's balance and nonce must stay unchanged.
/// </summary>
[TestType(TestType.Generic)]
class EmptySignatureTransaction : RdnTest
{
	Actor victim, attacker, bystander;
	List<Os> members;

	static readonly TimeSpan LivenessTimeout = TimeSpan.FromMinutes(2);

	public EmptySignatureTransaction() : base("Empty Signature Transaction Test") {}

	public override void Init()
	{
		members = CreateMinimalNetwork(allMembers: true);

		victim		= CreateActor(topUp: true);
		attacker	= CreateActor(topUp: true);
		bystander	= CreateActor(topUp: true);
	}

	public override void Logic()
	{
		AssertNetworkAlive();

		User victimBefore = FindUser(victim.User.Name);

		// 1. Every member must reject the unsigned transaction.
		List<string> accepted = [];

		foreach(Os m in members)
		{
			Assert(IsMember(m), $"{m.Name} is not a member, so its answer would say nothing about the signature check.");

			string error = SendUnsigned(m, victimBefore);

			if(error == null)
				accepted.Add(m.Name);
		}

		// 2. The network must stay alive: a member that took the transaction into its pool
		//    would throw while building its next vote and shut down (B3 + B5).
		AssertNetworkAlive();

		// 3. Nothing may have been taken from the victim.
		User victimAfter = FindUser(victim.User.Name);

		Assert(victimAfter.LastNonce == victimBefore.LastNonce, $"Victim's nonce changed from {victimBefore.LastNonce} to {victimAfter.LastNonce}: the unsigned transaction was executed.");
		Assert(victimAfter.Energy == victimBefore.Energy, $"Victim's energy changed from {victimBefore.Energy} to {victimAfter.Energy}: the unsigned transaction was executed.");

		Assert(accepted.Count == 0, $"Member(s) {string.Join(", ", accepted)} accepted a transaction with an empty signature.");
	}

	/// <summary> Sends the unsigned transaction from the attacker's node to a member. Returns the member's error, or null if it accepted it. </summary>
	string SendUnsigned(Os member, User from)
	{
		McvNode memberNode = GetNode(member);
		int lastConfirmed;

		lock(memberNode.Mcv.Lock)
			lastConfirmed = memberNode.Mcv.LastConfirmedRound.Id;

		var transfer = new UtilityTransfer();
		transfer.From	= EntityAddress.Parse(Net.Tables, $"User/{from.Id}");
		transfer.To		= EntityAddress.Parse(Net.Tables, $"User/{attacker.User.Id}");
		transfer.Energy	= Math.Max(1, from.Energy / 2);

		var t = new Transaction
		{
			User		= from.Name,
			Nonce		= from.LastNonce + 1,
			Expiration	= lastConfirmed + Net.P * 2,
			Tag			= Guid.NewGuid().ToByteArray(),
			Signature	= [] // Zero-length on the wire; the receiver reads it back as null.
		};

		t.AddOperation(transfer);

		try
		{
			var r = GetNode(attacker.Os).Peering.Call(memberNode.Settings.Peering.Endpoint, new PlaceTransactionsPpc { Transactions = [t] }, Flow);

			string error = r.Results.Single().Error;
			Flow.Log?.Report(this, $"{member.Name}: {error ?? "ACCEPTED"}");
			return error;
		}
		catch(Exception ex) when(ex is not OperationCanceledException)
		{
			// The member refused the call as a whole. That is a rejection too.
			Flow.Log?.Report(this, $"{member.Name}: call failed - {ex.Message}");
			return ex.Message;
		}
	}

	/// <summary> Pushes a legitimate transaction through and fails if a member stops or the network stalls first. </summary>
	void AssertNetworkAlive()
	{
		Task legit = Task.Run(() => UtilityTransactionU2U(attacker, bystander, e: 1));
		DateTime deadline = DateTime.UtcNow + LivenessTimeout;

		while(true)
		{
			List<string> stopped = members.Where(IsStopped).Select(i => i.Name).ToList();

			if(stopped.Count > 0)
			{
				Flow.Abort(); // Lets the legitimate transaction's wait loop end.
				throw new Exception($"Member(s) {string.Join(", ", stopped)} shut down after receiving a transaction with an empty signature.");
			}

			if(legit.IsCompleted)
			{
				legit.GetAwaiter().GetResult(); // Rethrows if the transaction failed.
				return;
			}

			if(DateTime.UtcNow > deadline)
			{
				Flow.Abort();
				throw new Exception($"The network confirmed no transaction within {LivenessTimeout} after receiving a transaction with an empty signature.");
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
