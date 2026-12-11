namespace Uccs.Net;

public class InfoPpc : McvPpc<InfoPpr>
{
	public override Result Execute()
	{
		RequireGraph();		

		return	new InfoPpr
				{
					Tables = Mcv.Tables.ToDictionary(i => i.Id, i => i.Name),
					Assets = Mcv.Assets.TailGraphEntities.ToArray()
				};
	}

	public override void Read(Reader reader)
	{
	}

	public override void Write(Writer writer)
	{
	}
}

public class InfoPpr : Result
{
	public Dictionary<byte, string>		Tables { get; set; }
	public Asset[]						Assets { get; set; }

	public override void Read(Reader reader)
	{
		Tables = reader.ReadDictionary(reader.ReadByte, reader.ReadASCII);
		Assets = reader.ReadArray<Asset>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Tables, writer.Write, writer.WriteASCII);
		writer.Write(Assets);
	}
}
