using System.Text;

namespace Uccs.Net;

public class RelatumTable : Table<StringId, Relatum>
{
	public RelatumTable(Mcv rds) : base(rds, McvTable.Relatum.ToString())
	{
	}
	
	public override Relatum Create()
	{
		return new Relatum(Mcv);
	}
	
 	public Relatum Find(string name)
 	{
		return Find(new StringId(name));
 	}
	
 	public Relatum Latest(string name)
 	{
		return Latest(new StringId(name));
 	}
}

public class FrientExecution : TableExecution<StringId, Relatum, RelatumTable>
{
	public FrientExecution(Execution execution) : base(execution.Mcv.Relatums, execution)
	{
	}

	public Relatum Create(string name)
	{
		var f = new Relatum(Execution.Mcv);

		f.Id = new StringId(name);

		return Affected[f.Id] = f;
	}

//	public Relatum Find(string name)
//	{
//		var e = Affected.Values.FirstOrDefault(i => i.Name == name);
//
//		if(e != null)
//			return e.Deleted ? null : e;
//
//		if(Parent != null)
//			return (Parent as FrientExecution).Find(name);
//
//		e = Execution.Round.Relatums.Affected.Values.FirstOrDefault(i => i.Name == name);
//
//		if(e != null)
//			return e.Deleted ? null : e;
//
//		return Table.Find(name);
//	}
//
//	public Relatum Affect(string name)
//	{
//		if(Affected.Values.FirstOrDefault(i => i.Name == name) is Relatum d)
//			return d;
//
//		if(Parent != null)
//			d = (Parent as FrientExecution).Find(name);
//		else if(Execution.Round.Relatums.Affected.Values.FirstOrDefault(i => i.Name == name) is Relatum x)
//			d = x;
//		else
//			d = Table.Find(name);
//
//		if(d != null)
//			return Affected[d.Id] = d.Clone() as Relatum;
//		else
//		{
//			//var b = Table.KeyToBid(name);
//			//
//			//int e = Execution.GetNextEid(Table, b);
//
//			d = new Relatum(Execution.Mcv);
//			d.Id = LastCreatedId = new AutoId(Execution.IncrementMetaInt(MetaEntityType.RelatumIdCounter));
//			d.Name = name;
//
//			return Affected[d.Id] = d;
//		}
//	}
}
