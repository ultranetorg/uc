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
/// Sends transactions without a valid signature straight to the member nodes, the way a hostile peer would.
/// The transaction spends the victim's spacetime, but the victim never signed it. <br/>
/// The signature is empty, cut off after the algorithm byte, of an unknown algorithm, random, or made with another key. <br/>
/// - Every member must reject every one of them. <br/>
/// - No member may shut down, and the network must keep confirming transactions. <br/>
/// - The victim's balance and nonce must stay unchanged.
/// </summary>
[TestType(TestType.Generic)]
class InvalidSignatureTransaction : RdnTest
{
	Actor victim, attacker, bystander;
	List<Os> members;

	static readonly TimeSpan LivenessTimeout = TimeSpan.FromMinutes(2);

	public InvalidSignatureTransaction() : base("Invalid Signature Transaction Test") {}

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

		List<string> accepted = [];

		foreach(var (name, sign) in InvalidSignatures())
		{
			// 1. Every member must reject the transaction.
			foreach(Os m in members)
			{
				Assert(IsMember(m), $"{m.Name} is not a member, so its answer would say nothing about the signature check.");

				string error = SendForged(m, victimBefore, name, sign);

				if(error == null)
					accepted.Add($"{m.Name} ({name})");
			}

			// 2. The network must stay alive: a bad signature must not crash a member, neither when it checks the
			//    transaction nor when it builds its next vote.
			AssertNetworkAlive();
		}

		// 3. Nothing may have been taken from the victim.
		User victimAfter = FindUser(victim.User.Name);

		Assert(victimAfter.LastNonce == victimBefore.LastNonce, $"Victim's nonce changed from {victimBefore.LastNonce} to {victimAfter.LastNonce}: a forged transaction was executed.");
		Assert(GetSpacetime(victimAfter) == GetSpacetime(victimBefore), $"Victim's spacetime changed from {GetSpacetime(victimBefore)} to {GetSpacetime(victimAfter)}: a forged transaction was executed.");

		Assert(accepted.Count == 0, $"Transactions with an invalid signature were accepted: {string.Join(", ", accepted)}.");
	}

	/// <summary> Each case gives the signature to put on a transaction. A valid one is the algorithm byte followed by 64 bytes. </summary>
	IEnumerable<(string Name, Func<Transaction, byte[]> Sign)> InvalidSignatures()
	{
		Secp256k1Key foreignKey = Secp256k1Key.Create();

		yield return ("empty",					t => []); // Zero-length on the wire; the receiver reads it back as null.
		yield return ("algorithm byte only",	t => [(byte)SignatureAlgorithm.Secp256k1]);
		yield return ("unknown algorithm",		t => [byte.MaxValue, ..RandomNumberGenerator.GetBytes(64)]);
		yield return ("random",					t => [(byte)SignatureAlgorithm.Secp256k1, ..RandomNumberGenerator.GetBytes(64)]);
		yield return ("another key",			t => Net.Cryptography.Sign(foreignKey, t.Hashify(Net), SigningFeatures.Deterministic));
	}

	/// <summary> Sends the transaction from the attacker's node to a member. Returns the member's error, or null if it accepted it. </summary>
	string SendForged(Os member, User from, string name, Func<Transaction, byte[]> sign)
	{
		McvNode memberNode = GetNode(member);

		var t = new Transaction
		{
			User		= from.Name,
			Nonce		= from.LastNonce + 1,
			Tag			= Guid.NewGuid().ToByteArray()
		};

		t.AddOperation(new UtilityTransfer(	EntityAddress.Parse(Net, $"User/{from.Id}"),
											EntityAddress.Parse(Net, $"User/{attacker.User.Id}"),
											new AssetAmount(Asset.Spacetime, GetSpacetime(from) / 2)));
		t.Signature = sign(t);

		try
		{
			var r = GetNode(attacker.Os).Peering.Call(memberNode.Settings.Peering.Endpoint, new PlaceTransactionsPpc { Transactions = [t] }, Flow);

			string error = r.Results.Single().Error;
			Flow.Log?.Report(this, $"{member.Name}, {name} signature: {error ?? "ACCEPTED"}");
			return error;
		}
		catch(Exception ex) when(ex is not OperationCanceledException)
		{
			// The member refused the call as a whole. That is a rejection too.
			Flow.Log?.Report(this, $"{member.Name}, {name} signature: call failed - {ex.Message}");
			return ex.Message;
		}
	}

	/// <summary> Pushes a legitimate transaction through and fails if a member stops or the network stalls first. </summary>
	void AssertNetworkAlive()
	{
		Task legit = Task.Run(() => UtilityTransactionU2U(attacker, bystander, st: 1));
		DateTime deadline = DateTime.UtcNow + LivenessTimeout;

		while(true)
		{
			List<string> stopped = members.Where(IsStopped).Select(i => i.Name).ToList();

			if(stopped.Count > 0)
			{
				Flow.Abort(); // Lets the legitimate transaction's wait loop end.
				throw new Exception($"Member(s) {string.Join(", ", stopped)} shut down after receiving a transaction with an invalid signature.");
			}

			if(legit.IsCompleted)
			{
				legit.GetAwaiter().GetResult(); // Rethrows if the transaction failed.
				return;
			}

			if(DateTime.UtcNow > deadline)
			{
				Flow.Abort();
				throw new Exception($"The network confirmed no transaction within {LivenessTimeout} after receiving a transaction with an invalid signature.");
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
