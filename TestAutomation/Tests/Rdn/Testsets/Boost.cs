using System;
using System.Collections.Generic;
using System.Linq;

using Uccs;
using Uccs.Net;
using Uccs.Nexus;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Transaction `Boost` tests. <br/>
/// Every case sends a correctly signed raw transaction straight to a member. Its only operation moves 1 byte of
/// spacetime, so the signer is never on the energy spenders list and only the boost touches its energy. <br/>
/// - Control: zero boost is accepted and confirmed, so the path itself works. <br/>
/// - Negative boost (-1,000,000,000,000) is rejected and creates no energy. <br/>
/// - A boost larger than the signer's energy is rejected and leaves no negative balance. <br/>
/// All cases run; failures are reported together.
/// </summary>
[TestType(TestType.Generic)]
class Boost : RdnTest
{
	const long MintAttempt = -1_000_000_000_000;

	Os minterOs, member;
	string minter;
	SecretKey minterKey;
	Actor bystander;

	public Boost() : base("Boost Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		member = Oses.First(IsMember);

		// The test signs raw transactions itself, so it needs the signer's secret key.
		minterKey	= SecretKey.Create();
		minterOs	= CreateOsNodePair();
		minter		= GetUnusedUserName();

		Wallet w = WalletCreate(minterOs, unlock: true);
		VaultExec(minterOs, $"wallet ak wallet={w.Name} alias={minter} key={minterKey.Secret.ToHex()}");
		minterOs.CreateSession(minter);
		UserCreate(minterOs, minter, minterKey.Puplic);
		TopUpUser(minter);

		bystander = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		Control(); // Throws: without a working path the other cases mean nothing.

		List<string> failures = [];

		foreach(var (name, test) in new (string, Action)[] { ("Negative boost", NegativeBoost), ("Unaffordable boost", UnaffordableBoost) })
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

	/// <summary> Zero boost goes through, so a rejection in the other cases is about the boost and nothing else. </summary>
	void Control()
	{
		User before = FindUser(minter);
		string error = SendSigned(before, boost: 0);

		Assert(error == null, $"Control transaction with zero boost was rejected: {error}");
		WaitForNonce(minter, before.LastNonce + 1);
	}

	/// <summary> `Energy -= Boost` with a negative boost would add energy to the signer. </summary>
	void NegativeBoost()
	{
		User before = FindUser(minter);
		string error = SendSigned(before, boost: MintAttempt);

		ConfirmMoreRounds();
		User after = FindUser(minter);

		Assert(error != null, $"{member.Name} accepted a transaction with Boost={MintAttempt}.");
		Assert(after.LastNonce == before.LastNonce, $"Minter's nonce changed from {before.LastNonce} to {after.LastNonce}: the transaction was executed.");
		Assert(after.Energy <= before.Energy, $"Minter's energy grew from {before.Energy} to {after.Energy}: a negative boost created energy.");
	}

	/// <summary> A boost the signer cannot pay must not leave a negative balance (the signer is not checked after paying the boost). </summary>
	void UnaffordableBoost()
	{
		User before = FindUser(minter);
		long boost = before.Energy + 1_000_000;
		string error = SendSigned(before, boost: boost);

		ConfirmMoreRounds();
		User after = FindUser(minter);

		Assert(after.Energy >= 0, $"Minter's energy is {after.Energy} after a transaction with Boost={boost} and a balance of {before.Energy}: the boost was charged without a balance check.");
		Assert(after.LastNonce == before.LastNonce, $"Minter's nonce changed from {before.LastNonce} to {after.LastNonce}: a transaction with Boost={boost} and a balance of {before.Energy} was executed.");
		Assert(error != null, $"{member.Name} accepted a transaction with Boost={boost} from a signer with {before.Energy} energy.");
	}

	/// <summary> Sends a correctly signed 1-byte spacetime transfer from the minter to the bystander with the given boost. Returns the member's error, or null if it accepted it. </summary>
	string SendSigned(User from, long boost)
	{
		McvNode memberNode = GetNode(member);
		int lastConfirmed;

		lock(memberNode.Mcv.Lock)
			lastConfirmed = memberNode.Mcv.LastConfirmedRound.Id;

		// Spacetime only: an energy transfer would put the signer on the energy spenders list, and that check
		// would catch a negative balance the boost check misses.
		var transfer = new UtilityTransfer();
		transfer.From		= EntityAddress.Parse(Net.Tables, $"User/{from.Id}");
		transfer.To			= EntityAddress.Parse(Net.Tables, $"User/{bystander.User.Id}");
		transfer.Spacetime	= 1;

		var t = new Transaction
		{
			User		= from.Name,
			Nonce		= from.LastNonce + 1,
			Expiration	= lastConfirmed + Net.P * 2,
			Boost		= boost,
			Tag			= Guid.NewGuid().ToByteArray()
		};

		t.AddOperation(transfer);
		t.Sign(Net, minterKey, SigningFeatures.Deterministic);

		try
		{
			var r = GetNode(minterOs).Peering.Call(memberNode.Settings.Peering.Endpoint, new PlaceTransactionsPpc { Transactions = [t] }, Flow);

			string e = r.Results.Single().Error;
			Flow.Log?.Report(this, $"Boost={boost}: {e ?? "ACCEPTED"}");
			return e;
		}
		catch(Exception ex) when(ex is not OperationCanceledException)
		{
			Flow.Log?.Report(this, $"Boost={boost}: call failed - {ex.Message}");
			return ex.Message;
		}
	}
}
