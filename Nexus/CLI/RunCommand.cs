using System.Reflection;
using Uccs.Net;
using Uccs.Rdn;

namespace Uccs.Nexus.CLI;

public class RunCommand : NexusCommand
{

	public RunCommand(NexusCli uos, List<Xon> args, Flow flow) : base(uos, args, flow)
	{
	}
	public RunCommand()
	{
	}

	public CommandAction Default()
	{
 		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Runs a new instance with command-line interface";
		a.Arguments =	[
							new ("profile", DIRPATH, "Path to local profile directory", ArgumentFlag.Optional),
							new ("zone", ZONE, "Zone name", ArgumentFlag.Optional),
						];

		a.Execute = () =>	{
								var b = Cli.Boot;

								Cli.Nexus = new Nexus(b, Cli.NexusSettings, Cli.VaultSettings, new Flow(nameof(Nexus), new Log()){WorkDirectory = b.Profile});
								Cli.Nexus.Vault.AuthenticationRequested += OnAuth;
								Cli.Nexus.RunRdn(new RdnNodeSettings(Cli.NexusSettings), new RealClock());

								Report($"UOS {nameof(Nexus)}");
								Report($"Name    : {Cli.Nexus.Settings.Name}");
								Report($"Version : {Assembly.GetEntryAssembly().GetName().Version}");
								Report($"Zone    : {Cli.NexusSettings.Zone}");
								Report($"Profile : {Cli.NexusSettings.Profile}");

								Cli.InteractOrWait(nameof(Name).ToLowerInvariant(), b.Profile, this, a, Cli.Nexus.Flow);

								Cli.Nexus.Vault.AuthenticationRequested -= OnAuth;
								Cli.Nexus.Stop();

								return null;
							};

		return a;
	}

	AuthenticationChoice OnAuth(string application, byte[] logo, string net, string user, PublicKey account)
	{
		var a = new Authentication
				{
					Application = application,
					//Logo		= logo,
					Net			= net,
					User		= user,
					Session		= Cryptography.RandomBytes(32), 
				};


		var w = Cli.Nexus.Vault.FindWallet(account)
				??
				throw new VaultException(VaultError.NotFound);
						
		w.PendingAuthentications.Add(a);

		return new AuthenticationChoice {Waiting = true};
	}
}