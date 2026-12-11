namespace Uccs.Net;

public class UtilityTransfer : Operation
{
	public EntityAddress	From { get; set; }
	public EntityAddress	To { get; set; }
	public AssetAmount		What { get; set; }
	public override string	Explanation => $"{What}, {From} -> {To}";

	public override bool	IsValid(McvNet net) =>	To.IsValid(net) && 
													From.IsValid(net) &&
													What.IsValid() &&
													What.Amount > 0;

	public UtilityTransfer()
	{
	}

	public UtilityTransfer(byte fromtable, AutoId from, byte totable, AutoId to, AssetAmount spacetime)
	{
		From	= new (fromtable, from);
		To		= new (totable, to);
		What	= spacetime;
	}

	public UtilityTransfer(EntityAddress from, EntityAddress to, AssetAmount spacetime)
	{
		From	= from;
		To		= to;
		What	= spacetime;
	}

	public override void Read(Reader reader)
	{
		From	= reader.Read<EntityAddress>();
		To		= reader.Read<EntityAddress>();
		What	= reader.Read<AssetAmount>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(From);
		writer.Write(To);
		writer.Write(What);
	}

	public override void Execute(Execution execution)
	{
		if(To.Id == AutoId.LastCreated && execution.FindExecution(To.Table).LastCreatedId == null)
		{
			Error = NothingLastCreated;
			return;
		}

		var to = execution.Affect(To.Table, To.Id) as IHolder;

		if(to == null)
		{
			Error = NotFound;
			return;
		}

		var from = execution.Affect(From.Table, From.Id) as IHolder;

		if(execution.Round.Id > 0)
		{
			if(from == null)
			{
				Error = NotFound;
				return;
			}

			if(!from.IsPermitted(execution, GetType(), User.Id))
			{
				Error = Denied;
				return;
			}
		}
		
		//if(What.Name == Asset.Spacetime)
		//{	
		//	if(execution.Round.Id > 0)
		//	{
		//		var f = from as ISpacetimeHolder;
		//
		//		if(f == null)
		//		{
		//			Error = NotSpacetimeHolder;
		//			return;
		//		}
		//		
		//		f.Spacetime	-= (long)What.Amount;
		//		
		//		execution.SpacetimeSpenders.Add(f);
		//	}
		//
		//	var t = to as ISpacetimeHolder;
		//
		//	if(t == null)
		//	{
		//		Error = NotSpacetimeHolder;
		//		return;
		//	}
		//
		//	t.Spacetime += (long)What.Amount;
		//}
		//else
		{
			var f = from as IAssetHolder;

			if(f == null)
			{
				Error = NotAssetHolder;
				return;
			}
				
			execution.AffectBalance(f, What.Name, -What.Amount, ref Error);		if(Error != null) return;
			
			var t = to as IAssetHolder;

			if(t == null)
			{
				Error = NotAssetHolder;
				return;
			}
				
			execution.AffectBalance(t, What.Name, What.Amount, ref Error);		if(Error != null) return;
		}
	}
}
