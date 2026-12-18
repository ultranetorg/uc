using System;
using System.Collections.Generic;
using System.Numerics;
using System.Text;

using Uccs;
using Uccs.Net;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Who may create money with the asset operations. <br/>
/// - Control: a user creates an asset, emits it and transfers it to themselves, so the path itself works. <br/>
/// - Nobody but the owner may emit an asset. <br/>
/// - Nobody may register an asset with the name of spacetime (`st`): its owner could emit spacetime. If it is
///   possible, the test goes on and reports how much spacetime the user could create. <br/>
/// All cases run; failures are reported together.
/// </summary>
[TestType(TestType.Generic)]
class AssetEmission : RdnTest
{
	const string AssetName = "testmoney";
	static readonly BigInteger Emission = 1_000;

	Actor owner, stranger;

	public AssetEmission() : base("Asset Emission Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		// The default top-up covers the fee for creating an asset.
		owner		= CreateActor(topUp: true);
		stranger	= CreateActor(topUp: true);
	}

	public override void Logic()
	{
		Control(); // Throws: without a working path the other cases mean nothing.

		List<string> failures = [];

		foreach(var (name, test) in new (string, Action)[] { ("Emission by a stranger", EmissionByStranger), ("Spacetime as an asset", SpacetimeAsset) })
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

	void Control()
	{
		TransactionApe t = Create(owner, AssetName);
		Assert(t.Status == TransactionStatus.Confirmed, $"Could not create the asset '{AssetName}': {Error(t)}");

		t = Emit(owner, AssetName, Emission);
		Assert(t.Status == TransactionStatus.Confirmed, $"The owner could not emit '{AssetName}': {Error(t)}");

		t = Withdraw(owner, AssetName, 1);
		Assert(t.Status == TransactionStatus.Confirmed, $"The owner could not transfer '{AssetName}' from the asset: {Error(t)}");

		BigInteger balance = Balance(owner, AssetName);
		Assert(balance == 1, $"The owner has {balance} '{AssetName}' after a transfer of 1.");
	}

	void EmissionByStranger()
	{
		BigInteger before = AssetBalance(AssetName);
		TransactionApe t = Emit(stranger, AssetName, Emission * 1_000);
		BigInteger after = AssetBalance(AssetName);

		Assert(t.Status != TransactionStatus.Confirmed && after == before, $"A user who does not own '{AssetName}' changed its balance from {before} to {after}.");
	}

	void SpacetimeAsset()
	{
		BigInteger before = Balance(stranger, Asset.Spacetime);
		BigInteger amount = BigInteger.Pow(10, 15);

		TransactionApe t = Create(stranger, Asset.Spacetime);

		if(t.Status != TransactionStatus.Confirmed)
			return;

		t = Emit(stranger, Asset.Spacetime, amount);

		if(t.Status == TransactionStatus.Confirmed)
			t = Withdraw(stranger, Asset.Spacetime, amount);

		throw new Exception($"A user registered '{Asset.Spacetime}' as their own asset. After emitting {amount} of it, their spacetime balance went from {before} to {Balance(stranger, Asset.Spacetime)}. Last transaction: {t.Status} {Error(t)}");
	}

	TransactionApe Create(Actor a, string name)
	{
		// The creator proves that they own the key the asset is identified by; any key will do.
		Secp256k1Key key = Secp256k1Key.Create();
		byte[] hash = Cryptography.Hash(Encoding.ASCII.GetBytes(Asset.FormatAddress(Net.Address, name)));

		return Transact(a, new AssetCreation
							{
								Name		= name,
								Units		= "unit",
								Key			= key.Public,
								Signature	= Cryptography.Iccp.Sign(key, hash, SigningFeatures.Deterministic)
							});
	}

	TransactionApe Emit(Actor a, string name, BigInteger amount) => Transact(a, new MoneyEmission { Amount = new AssetAmount(name, amount) });

	/// <summary> Transfers from the asset itself, where the emitted money appears, to the user. </summary>
	TransactionApe Withdraw(Actor a, string name, BigInteger amount)
	{
		return Transact(a, new UtilityTransfer(	new EntityAddress((byte)McvTable.Asset, new StringId(name)),
												new EntityAddress((byte)McvTable.User, a.User.Id),
												new AssetAmount(name, amount)));
	}

	TransactionApe Transact(Actor a, Operation operation)
	{
		TransactionApe t = TransactUntilSettled(a.Os, [operation], a.User.Name);

		Flow.Log?.Report(this, $"{a.User.Name}, {operation.GetType().Name}: {t.Status} {Error(t)}");

		return t;
	}

	static string Error(TransactionApe t) => t.Error;

	BigInteger Balance(Actor a, string asset) => (FindUser(a.User.Name) as IAssetHolder).GetBalance(asset);

	/// <summary> How much of the asset was emitted and not transferred away yet. </summary>
	BigInteger AssetBalance(string name)
	{
		Mcv mcv = GetNode(Oses[0]).Mcv;

		lock(mcv.Lock)
			return (mcv.Assets.Latest(name) as IAssetHolder).GetBalance(name);
	}
}
