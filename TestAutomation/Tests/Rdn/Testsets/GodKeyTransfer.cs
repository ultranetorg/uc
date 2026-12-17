using System;

using Uccs;
using Uccs.Net;
using Uccs.Nexus;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// An account registered with the genesis ("God") key must not create spacetime. <br/>
/// The God private key is a public constant (`Mcv.God`). `UtilityTransfer` used to skip debiting the source
/// when the signer's key was the God key, while still crediting the receiver. <br/>
/// - Anyone can register an account with the God key (Is this an issue?). <br/>
/// - A transfer larger than the God account's balance fails, and the receiver gets nothing. <br/>
/// - A transfer within its balance moves the spacetime, and the two balances together do not grow.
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
		WalletAddKey(godOs, w, god, Mcv.God);
		godOs.CreateSession(god);
		UserCreate(godOs, god, Mcv.God.Public);

		// Give it a known balance, so "more than it has" and "within it" are both well defined.
		UtilityTransactionU2U(Oses[0], Net.Father0Id, Net.Father0Name, FindUser(god).Id, st: GodFunding);
	}

	public override void Logic()
	{
		// 1. More than the God account has. With the exemption it would mint the difference.
		(long godBefore, long receiverBefore) = Balances();
		long tooMuch = godBefore + 1_000_000_000;

		TransactionStatus status = Transfer(tooMuch);
		(long godAfter, long receiverAfter) = Balances();

		Assert(status != TransactionStatus.Confirmed, $"A God-key account transferred {tooMuch} spacetime while holding {godBefore}.");
		Assert(receiverAfter == receiverBefore, $"Receiver's spacetime changed from {receiverBefore} to {receiverAfter} after a failed God-key transfer.");

		// 2. Within its balance: the spacetime moves, it is not copied.
		(godBefore, receiverBefore) = (godAfter, receiverAfter);

		status = Transfer(Affordable);
		(godAfter, receiverAfter) = Balances();

		Assert(status == TransactionStatus.Confirmed, $"A God-key transfer of {Affordable} spacetime within the balance of {godBefore} was not confirmed: {status}.");
		Assert(receiverAfter - receiverBefore == Affordable, $"Receiver got {receiverAfter - receiverBefore} spacetime, expected {Affordable}.");
		Assert(godBefore - godAfter >= Affordable, $"God account paid {godBefore - godAfter} spacetime for a transfer of {Affordable}: the source was not debited.");
		Assert(godAfter + receiverAfter <= godBefore + receiverBefore, $"Spacetime was created: the two balances went from {godBefore + receiverBefore} to {godAfter + receiverAfter}.");
	}

	/// <summary> Sends spacetime from the God account to the receiver and waits until it is confirmed or fails. </summary>
	TransactionStatus Transfer(long amount)
	{
		var transfer = new UtilityTransfer(	EntityAddress.Parse(Net, $"User/{FindUser(god).Id}"),
											EntityAddress.Parse(Net, $"User/{receiver.User.Id}"),
											new AssetAmount(Asset.Spacetime, amount));

		TransactionApe t = TransactUntilSettled(godOs, [transfer], god);

		Flow.Log?.Report(this, $"God-key transfer of {amount}: {t.Status} {t.Error}");

		return t.Status;
	}

	(long god, long receiver) Balances() => (GetBalance(god), GetBalance(receiver.User.Name));
}
