using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

using Uccs;
using Uccs.Net;
using Uccs.Nexus;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Transfers with an amount the network must not accept. <br/>
/// Every case sends a correctly signed raw transaction straight to a member, so the checks on the sender's own
/// node are skipped and the member has to reject it by itself. <br/>
/// - Control: a transfer of 1 spacetime is accepted and confirmed, so the path itself works. <br/>
/// - Negative amount: would take spacetime from the receiver and give it to the sender. <br/>
/// - Zero amount. <br/>
/// - More than the sender's balance: would leave a negative balance. <br/>
/// All cases run; failures are reported together.
/// </summary>
[TestType(TestType.Generic)]
class TransferAmount : RdnTest
{
	Os senderOs, member;
	string sender;
	Secp256k1Key senderKey;
	Actor receiver;

	public TransferAmount() : base("Transfer Amount Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		member = Oses.First(IsMember);

		// The test signs raw transactions itself, so it needs the sender's secret key.
		senderKey	= Secp256k1Key.Create();
		senderOs	= CreateOsNodePair();
		sender		= GetUnusedUserName();

		Wallet w = WalletCreate(senderOs, unlock: true);
		WalletAddKey(senderOs, w, sender, senderKey);
		senderOs.CreateSession(sender);
		UserCreate(senderOs, sender, senderKey.Public);
		TopUpUser(sender);

		receiver = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		Control(); // Throws: without a working path the other cases mean nothing.

		List<string> failures = [];

		foreach(var (name, amount) in new (string, BigInteger)[]
									  {
										("Negative amount",				-1_000_000),
										("Zero amount",					0),
										("More than the balance",		GetBalance(sender) + 1)
									  })
		{
			try
			{
				ExpectRejected(amount);
			}
			catch(Exception ex) when(ex is not OperationCanceledException)
			{
				failures.Add($"{name}: {ex.Message}");
			}
		}

		Assert(failures.Count == 0, string.Join(Environment.NewLine, failures));
	}

	/// <summary> A valid amount goes through, so a rejection in the other cases is about the amount and nothing else. </summary>
	void Control()
	{
		User before = FindUser(sender);
		long receiverBefore = GetBalance(receiver.User.Name);
		string error = SendSigned(before, 1);

		Assert(error == null, $"Control transfer of 1 spacetime was rejected: {error}");
		WaitForNonce(sender, before.LastNonce + 1);

		long senderDiff = GetBalance(sender) - GetSpacetime(before);
		long receiverDiff = GetBalance(receiver.User.Name) - receiverBefore;
		Assert(senderDiff == -1 && receiverDiff == 1, $"Control transfer of 1 spacetime changed the sender's balance by {senderDiff} and the receiver's by {receiverDiff}.");
	}

	/// <summary> The member refuses the transfer, and nothing changes even after more rounds are confirmed. </summary>
	void ExpectRejected(BigInteger amount)
	{
		User before = FindUser(sender);
		long receiverBefore = GetBalance(receiver.User.Name);
		string error = SendSigned(before, amount);

		ConfirmMoreRounds();

		User after = FindUser(sender);
		long senderDiff = GetSpacetime(after) - GetSpacetime(before);
		long receiverDiff = GetBalance(receiver.User.Name) - receiverBefore;

		Assert(senderDiff == 0 && receiverDiff == 0, $"A transfer of {amount} spacetime changed the sender's balance by {senderDiff} and the receiver's by {receiverDiff}.");
		Assert(after.LastNonce == before.LastNonce, $"The sender's nonce changed from {before.LastNonce} to {after.LastNonce}: a transfer of {amount} spacetime was executed.");
		Assert(error != null, $"{member.Name} accepted a transfer of {amount} spacetime.");
	}

	/// <summary> Sends a correctly signed spacetime transfer from the sender to the receiver. Returns the member's error, or null if it accepted it. </summary>
	string SendSigned(User from, BigInteger amount)
	{
		McvNode memberNode = GetNode(member);

		var t = new Transaction
		{
			User		= from.Name,
			Nonce		= from.LastNonce + 1,
			Tag			= Guid.NewGuid().ToByteArray()
		};

		t.AddOperation(new UtilityTransfer(	EntityAddress.Parse(Net, $"User/{from.Id}"),
											EntityAddress.Parse(Net, $"User/{receiver.User.Id}"),
											new AssetAmount(Asset.Spacetime, amount)));
		t.Sign(Net, senderKey, SigningFeatures.Deterministic);

		try
		{
			var r = GetNode(senderOs).Peering.Call(memberNode.Settings.Peering.Endpoint, new PlaceTransactionsPpc { Transactions = [t] }, Flow);

			string e = r.Results.Single().Error;
			Flow.Log?.Report(this, $"Amount={amount}: {e ?? "ACCEPTED"}");
			return e;
		}
		catch(Exception ex) when(ex is not OperationCanceledException)
		{
			Flow.Log?.Report(this, $"Amount={amount}: call failed - {ex.Message}");
			return ex.Message;
		}
	}
}
