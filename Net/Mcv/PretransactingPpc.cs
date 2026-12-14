namespace Uccs.Net;

public class PretransactingPpc : McvPpc<PretransactingPpr>
{
	public string User { get; set; }

	public override Result Execute()
	{
		RequireGraph();
		
		lock(Mcv)
		{
			var u = Mcv.Users.Latest(User);

			return  new PretransactingPpr
					{
						GraphHash	= Mcv.GraphHash,
						NextNonce	= u?.LastNonce + 1 ?? 0,
					};
		}
	}

	public override void Read(Reader reader)
	{
		User = reader.ReadASCII();
	}

	public override void Write(Writer writer)
	{
		writer.WriteASCII(User);
	}
}

public class PretransactingPpr : Result
{
	public byte[]		GraphHash { get; set; }
	public int			NextNonce { get; set; }

	public override void Read(Reader reader)
	{
		GraphHash	= reader.ReadHash();
		NextNonce	= reader.Read7BitEncodedInt();
	}

	public override void Write(Writer writer)
	{
		writer.Write(GraphHash);
		writer.Write7BitEncodedInt(NextNonce);
	}
}
