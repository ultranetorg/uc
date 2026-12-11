using System.Reflection;

namespace Uccs.Net;

public class AssetCommand : McvCommand
{
	public AssetCommand()
	{
	}

	public AssetCommand(McvCli program, List<Xon> args, Flow flow) : base(program, args, flow)
	{
	}

	public CommandAction Create_C()
	{
		const string name = nameof(name);
		const string units = nameof(units);
		const string key = nameof(key);
		const string signature = nameof(signature);

		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Creates a new asset";
		a.Arguments =	[
							new (name,		NAME,	"Name of asset in this netwotk"),
							new (units,		NAME,	"Minimal unit name"),
							new (key,		PUBKEY, "Public key that is used to globally identify asset owner"),
							new (signature, HEX,	"Proof of asset ownership"),
							ByArgument("Name of the user that creates the asset")
						];

		a.Execute = () =>	{
								Flow.CancelAfter(Cli.Settings.PpcTimeout);

								return	new AssetCreation
										{
											Name		= GetString(name),
											Units		= GetString(units),
											Key			= GetPublicKey(key),
											Signature	= GetBytes(signature)
										};
							};
		return a;
	}

	public CommandAction MoneyEmission_ME()
	{
		const string amount = nameof(amount);

		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Creates a new asset";
		a.Arguments =	[
							new (amount, ASAM,	"New balance of the asset"),
							ByArgument("Name of the user that has permittions to emit money")
						];

		a.Execute = () =>	{
								Flow.CancelAfter(Cli.Settings.PpcTimeout);

								return	new MoneyEmission
										{
											Amount = Find(amount).Parse(AssetAmount.Parse),
										};
							};
		return a;
	}
}
