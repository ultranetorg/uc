using System.Linq;

using Uccs.Nexus;

using TestAutomation.ParamProber;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Tests importing of an existing account to a wallet using an account private key with `wallet ak` command.
/// - Key import into a default wallet ('name' parameter is not specified).
/// - Default case. Smoke test.
/// - Importing account into a wallet that does not exist. Exception expected.
/// - Importing a bad key. Exception expected.
/// Command parameters fuzzy tested.
/// </summary>
[TestType(TestType.CommandLine)]
class WalletImportAccountByKey : RdnTest
{
	Actor a;
	Wallet newWallet;
	string key = "C9DCB9AB27B3E38D5709F0EF7F1B7B406F5DCCE7F2B7A1B4542DAE2FF6A39D90";

	public WalletImportAccountByKey() : base("Wallet Import Account By Key")
	{ }

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: false);
		newWallet = WalletCreate(a.Os, "new_wallet", unlock: true);
	}

	public override void Logic()
	{
		// When 'name' is not specified, account is added to the default wallet.
		VaultExec(a.Os, $"wallet ak key={key}");
		Assert(a.Os.Nexus.Vault.Wallets[0].Keys.Count == 1);

		// Default case. Smoke test.
		VaultExec(a.Os, $"wallet ak name={newWallet.Name} alias={GetUnusedUserName()} key={key}");
		Assert(a.Os.Nexus.Vault.Wallets.First(w => w.Name == newWallet.Name).Keys.Count == 1);

		// Importing account into a wallet that does not exist. Exception expected.
		ExpectException(() => VaultExec(a.Os, $"wallet ak name=no_such_wallet key={key}"));

		// Importing a bad key. Exception expected.
		ExpectException(() => VaultExec(a.Os, $"wallet ak name={newWallet.Name} key={key[..5]}"));

		ParamsTest();
	}

	void ParamsTest()
	{
		void f(string s, ProbeType pt) { ExpectException(() => VaultExec(a.Os, s)); };

		// `alias` is not probed: it is only a hint, any text is accepted.
		Prober.Probe($"wallet ak name={{0}} alias={GetUnusedUserName()} key={key}", f);
		Prober.Probe($"wallet ak name={newWallet.Name} alias={GetUnusedUserName()} key={{0}}", f);
	}
}
