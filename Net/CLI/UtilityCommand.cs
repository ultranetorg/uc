using System.Reflection;

namespace Uccs.Net;

public class UtilityCommand : McvCommand
{
	public UtilityCommand()
	{
	}

	public UtilityCommand(McvCli program, List<Xon> args, Flow flow) : base(program, args, flow)
	{
	}

	public CommandAction Transfer_T()
	{
		const string from = nameof(from);
		const string to = nameof(to);
		const string what = nameof(what);

		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Send utility from one account to another.";
		a.Arguments =  [new (from,		EA, "Source entity type and id where utility are credited from"),
						new (to,		EA, "Destination entity type and id where utility are credited to"),
						new (what,		ASAM, "Amount of space-time to be transferred"),
						ByArgument("Name of the user eligible to withdraw the asset from the source entity")];

		a.Execute = () =>	{
								Flow.CancelAfter(Cli.Settings.TransactingTimeout);

								var f = EntityAddress.Parse(Cli.Net, GetString(from));
								var t = EntityAddress.Parse(Cli.Net, GetString(to));

								return new UtilityTransfer(f, t, One(what).Parse(AssetAmount.Parse));
							};

		return a;
	}
}
