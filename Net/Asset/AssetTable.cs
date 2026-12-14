using System.Text;

namespace Uccs.Net;

public class AssetTable : Table<StringId, Asset>
{
	public AssetTable(Mcv mcv) : base(mcv, McvTable.Asset.ToString())
	{
	}
	
	public override Asset Create()
	{
		return new Asset(Mcv);
	}

	public StringId GetId(string name)
	{
		return new StringId(Encoding.ASCII.GetBytes(name));
	}
	
 	public Asset Find(string address)
 	{
		return Find(GetId(address));
 	}

	public virtual Asset Latest(string name)
	{
		return Latest(GetId(name));
	}
}

public class AssetExecution : TableExecution<StringId, Asset, AssetTable>
{
	public AssetExecution(Execution execution) : base(execution.Mcv.Assets, execution)
	{
	}

	public Asset Create(string name)
	{
		var a = new Asset(Execution.Mcv)
				{
					Id = Table.GetId(name)
				};

		return Affected[a.Id] = a;
	}

	public Asset Find(string address)
 	{
		return Find(Table.GetId(address));
 	}
}
