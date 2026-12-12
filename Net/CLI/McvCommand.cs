using System.Globalization;

namespace Uccs.Net;

public abstract class McvCommand : NetCommand
{
	public Action							Transacted;
	new protected McvCli					Cli => base.Cli as McvCli;

	public static readonly ArgumentType		ASAM	= new ("ASSET AMOUNT",	@"Asset name and its amount",			[new AssetAmount("tiken", 1234), new AssetAmount("eth", 300)]);
	public static readonly ArgumentType		BOOL	= new ("BOOL",			@"Yes or No",							["yes, no"]);
	public static readonly ArgumentType		YEARS	= new ("YEARS",			@"Number of years, in [1..10] range",	["5"]);
	public static readonly ArgumentType		ET		= new ("ET",			@"Entity Type",							[McvTable.User, McvTable.Relatum]);
	public static readonly ArgumentType		EA		= new ("EA",			@"Entity address as {TableName}/{EID}",	[EntityAddress.Format(McvTable.User, new AutoId(1111)), 
																													 EntityAddress.Format(McvTable.User, new AutoId(333)), 
																													 EntityAddress.Format(McvTable.User, new AutoId(1234567))]);

	public static Argument					ByArgument(string description = "Name of the user") => new (ByKeyword, NAME, description);

	protected McvCommand(McvCli cli, List<Xon> args, Flow flow) : base(args, flow)
	{
		base.Cli = cli;
	}

	protected McvCommand()
	{
	}

	protected void ReportPreambule()
	{
	}

	protected void ReportNetwork()
	{
	}

	public Rp Ppc<Rp>(Ppc<Rp> call) where Rp : Result
	{
		var rp = Api<Rp>(new PpcApc {Request = call});
 
 		//if(rp.Error != null)
 		//	throw rp.Error;
 
		return rp;
	}

	protected AutoId GetAutoId(string paramenter)
	{
		var p = Find(paramenter);

		if(p != null)
			return AutoId.Parse(p.Get<string>());
		else
			throw new SyntaxException($"Parameter '{paramenter}' not provided");
	}

	protected long GetSpacetime(string paramenter, long def)
	{
		var p = Find(paramenter);

		if(p != null)
			return User.ParseSpacetime(p.Get<string>());
		else
			return def;
	}

	protected ushort GetUInt16(string paramenter)
	{
		var p = Find(paramenter);

		if(p != null)
			return ushort.Parse(p.Get<string>(), NumberStyles.AllowThousands);
		else
			throw new SyntaxException($"Parameter '{paramenter}' not provided");
	}

	protected long GetUInt16(string paramenter, ushort def)
	{
		var p = Find(paramenter);

		if(p != null)
			return ushort.Parse(p.Get<string>(), NumberStyles.AllowThousands);
		else
			return def;
	}

}
