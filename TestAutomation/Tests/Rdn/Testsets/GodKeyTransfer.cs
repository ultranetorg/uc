using System;

using Uccs;
using Uccs.Net;
using Uccs.Nexus;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// An account registered with the genesis ("God") key must not create energy. <br/>
/// The God private key is a public constant (`Mcv.God`). `UtilityTransfer` used to skip debiting the source
/// when the signer's key was the God key, while still crediting the receiver. <br/>
/// - Anyone can register an account with the God key (Is this an issue?). <br/>
/// - A transfer larger than the God account's balance fails, and the receiver gets nothing. <br/>
/// - A transfer within its balance moves the energy, and the two balances together do not grow.
/// </summary>
[TestType(TestType.Generic)]
class GodKeyTransfer : RdnTest
{
	const long GodFunding = 1_000_000;
	const long Affordable = 1_000;

	Os godOs;
	string god;
	Actor receiver;

	public GodKeyTransfer() : base("God Key Transfer Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		receiver = CreateActor(topUp: true);

		// The attacker imports the published God private key and registers an account with it.
		godOs	= CreateOsNodePair();
		god		= GetUnusedUserName();

		Wallet w = WalletCreate(godOs, unlock: true);
		VaultExec(godOs, $"wallet ak wallet={w.Name} alias={god} key={Mcv.God.Secret.ToHex()}");
		godOs.CreateSession(god);
		UserCreate(godOs, god, Mcv.God.Puplic);

		// Give it a known balance, so "more than it has" and "within it" are both well defined.
		UtilityTransactionU2U(Oses[0], Net.Father0Id, Net.Father0Name, FindUser(god).Id, e: GodFunding);
	}

	public override void Logic()
	{
		// 1. More than the God account has. With the exemption it would mint the difference.
		(long godBefore, long receiverBefore) = Balances();
		long tooMuch = godBefore + 1_000_000_000;

		TransactionStatus status = Transfer(tooMuch);
		(long godAfter, long receiverAfter) = Balances();

		Assert(status != TransactionStatus.Confirmed, $"A God-key account transferred {tooMuch} energy while holding {godBefore}.");
		Assert(receiverAfter == receiverBefore, $"Receiver's energy changed from {receiverBefore} to {receiverAfter} after a failed God-key transfer.");

		// 2. Within its balance: the energy moves, it is not copied.
		(godBefore, receiverBefore) = (godAfter, receiverAfter);

		status = Transfer(Affordable);
		(godAfter, receiverAfter) = Balances();

		Assert(status == TransactionStatus.Confirmed, $"A God-key transfer of {Affordable} energy within the balance of {godBefore} was not confirmed: {status}.");
		Assert(receiverAfter - receiverBefore == Affordable, $"Receiver got {receiverAfter - receiverBefore} energy, expected {Affordable}.");
		Assert(godBefore - godAfter >= Affordable, $"God account paid {godBefore - godAfter} energy for a transfer of {Affordable}: the source was not debited.");
		Assert(godAfter + receiverAfter <= godBefore + receiverBefore, $"Energy was created: the two balances went from {godBefore + receiverBefore} to {godAfter + receiverAfter}.");
	}

	/// <summary> Sends energy from the God account to the receiver and waits until it is confirmed or fails. </summary>
	TransactionStatus Transfer(long energy)
	{
		var transfer = new UtilityTransfer();
		transfer.From	= EntityAddress.Parse(Net.Tables, $"User/{FindUser(god).Id}");
		transfer.To		= EntityAddress.Parse(Net.Tables, $"User/{receiver.User.Id}");
		transfer.Energy	= energy;

		TransactionApe t = TransactUntilSettled(godOs, [transfer], god);

		Flow.Log?.Report(this, $"God-key transfer of {energy}: {t.Status} {t.Error}");

		return t.Status;
	}

	(long god, long receiver) Balances() => (FindUser(god).Energy, FindUser(receiver.User.Name).Energy);
}
