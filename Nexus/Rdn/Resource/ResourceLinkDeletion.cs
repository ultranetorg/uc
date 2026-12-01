namespace Uccs.Rdn;

public class ResourceLinkDeletion : RdnOperation
{
	public AutoId	Source { get; set; }
	public int		Index { get; set; }
	
	public override string	Explanation => $"Source={Source}, Index={Index}";
	public override bool	IsValid(McvNet net) => true;

	public ResourceLinkDeletion()
	{
	}

	public ResourceLinkDeletion(AutoId source, int destination)
	{
		Source = source;
		Index = destination;
	}

	public override void Write(Writer writer)
	{
		writer.Write(Source);
		writer.Write7BitEncodedInt(Index);
	}
	
	public override void Read(Reader reader)
	{
		Source	= reader.Read<AutoId>();
		Index	= reader.Read7BitEncodedInt();
	}

	public override void Execute(RdnExecution execution)
	{
		if(RequireResourceAccess(execution, Source, out var sd, out var sr) == false)
			return;

		if(Index >= sr.Outbounds.Length)
		{
			Error = NotFound;
			return;
		}

		var l = sr.Outbounds[Index];

		if(l.Type.HasFlag(ResourceLinkType.Dependency) && sr.Flags.HasFlag(ResourceFlags.Locked)) /// a resource with dependent ones cant change its own dependencies
		{
			Error = Locked;
			return;
		}

		sr = execution.Resources.Affect(Source);
		sr.RemoveOutbound(l.Destination);

		var dr = execution.Resources.Affect(l.Destination);
		dr.RemoveInbound(Source);

		sd = execution.Domains.Affect(sd.Id);
		execution.Free(User, sd, execution.Net.EntityLength);

		if(l.Type.HasFlag(ResourceLinkType.Dependency) && dr.Flags.HasFlag(ResourceFlags.Dependable))
		{	
			execution.Free(User, sd, dr.DataLength);

			if(!dr.HasDependables(execution))
			{
				dr.Flags &= ~ResourceFlags.Locked;
			}
		}

		execution.DecreaseEnergyRating(User);
	}
}
