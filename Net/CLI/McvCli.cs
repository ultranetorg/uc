using System.Reflection;

namespace Uccs.Net;

public abstract class McvCli : NetCli
{
	public McvNodeSettings	Settings;
	public McvNet			Net;
	public McvNode			Node;

	public McvCli()
	{
	}

	public McvCli(NexusSettings nexussettings, McvNodeSettings settings, McvApiClient api)
	{
		NexusSettings = nexussettings;
		Settings = settings;
		Api = api;
	}

	public override void Collect()
	{
		base.Collect();

		Commands.Add(typeof(BatchCommand));
		Commands.Add(typeof(LogCommand));
		Commands.Add(typeof(UserCommand));
		Commands.Add(typeof(AssetCommand));
		Commands.Add(typeof(UtilityCommand));
	}

	public override void PostExecute(IEnumerable<Xon> args, Command command, object result, Flow flow)
	{
		var c = command as McvCommand;

		if(result is Operation || result is IEnumerable<Operation>)
		{
			Operation[] ops = result is Operation o ? [o] : [..result as IEnumerable<Operation>];

			//var u = c.Api<UserPpr>(new PpcApc {Request = new UserPpc(c.GetString(McvCommand.ByArg))});

			if(c.Has("estimate"))
			{
				var rp = c.Api<PretransactingPpr>(new EstimateOperationApc {Operations = ops, User = c.GetString(NetCommand.ByKeyword)});
				flow.Log.Dump(rp);
			}
			else
			{
				var t = c.Transact(	Api as McvApiClient, 
									ops, 
									c.GetString(NetCommand.ByKeyword), 
									c.GetLong(NetCommand.BoostKeyword, 0), 
									c.GetEnum(NetCommand.AORKeyword, ActionOnResult.CancelOnFailure));

				c.Transacted?.Invoke();
			}
		}
	}
}
