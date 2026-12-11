namespace Uccs.Rdn;

public class ResourceUpdation : RdnOperation
{
	public AutoId				Resource { get; set; }
	public ResourceChanges		Changes	{ get; set; }
	public ResourceData			Data { get; set; }

	public override bool		IsValid(McvNet net) => (!Changes.HasFlag(ResourceChanges.SetData) || Data.Value.Length <= ResourceData.LengthMax) &&
														(!Changes.HasFlag(ResourceChanges.SetData) || !Changes.HasFlag(ResourceChanges.NullData));
	public override string		Explanation => $"{Resource}, [{Changes}], {(Data == null ? null : $", Data={{{Data}}}")}";

	public ResourceUpdation()
	{
	}

	public ResourceUpdation(AutoId resource)
	{
		Resource = resource;
	}

	public void Change(ResourceData data)
	{
		Data = data;
		
		if(data != null)
			Changes = ResourceChanges.SetData;
		else
			Changes = ResourceChanges.NullData;
	}

	public void MakeDependable()
	{
		Changes |= ResourceChanges.Dependable;
	}

	public void MakeRecursive()
	{
		Changes |= ResourceChanges.Recursive;
	}

	public override void Read(Reader reader)
	{
		Resource	= reader.Read<AutoId>();
		Changes		= (ResourceChanges)reader.ReadByte();
		
		if(Changes.HasFlag(ResourceChanges.SetData))	Data = reader.Read<ResourceData>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Resource);
		writer.Write((byte)Changes);

		if(Changes.HasFlag(ResourceChanges.SetData))	writer.Write(Data);
	}

	public override void Execute(RdnExecution execution)
	{
		var rs = new HashSet<AutoId>();

		if(RequireResourceAccess(execution, Resource, out var d, out var x) == false)
			return;

		d = execution.Domains.Affect(d.Id);
		
		void execute(AutoId resource)
		{
			var r = execution.Resources.Affect(resource);

			if(!rs.Add(r.Id))
				return;

			if(Changes.HasFlag(ResourceChanges.SetData))
			{
				if(r.Flags.HasFlag(ResourceFlags.Locked))
				{
					Error = Locked;
					return;
				}

				if(r.Flags.HasFlag(ResourceFlags.Data))
				{
					execution.Free(User, d, r.Data.Value.Length);
				}

				UpdateReleasesIfRexInvolved(r.Data, Data, execution);

				r.Flags		|= ResourceFlags.Data;
				r.Data		= Data;
				r.Updated	= execution.Time;

				execution.Allocate(User, d, r.Data.Value.Length, ref Error);		if(Error != null) return;
			}
			else if(Changes.HasFlag(ResourceChanges.NullData))
			{
				if(r.Flags.HasFlag(ResourceFlags.Locked))
				{
					Error = Locked;
					return;
				}

				if(!r.Flags.HasFlag(ResourceFlags.Data))
				{
					Error = NoData;
					return;
				}

				execution.Free(User, d, r.Data.Value.Length);

				r.Flags	&= ~ResourceFlags.Data;
				r.Data = null;
			}

			if(Changes.HasFlag(ResourceChanges.Dependable))
			{
				if(r.Flags.HasFlag(ResourceFlags.Dependable))
				{
					Error = AlreadySet;
					return;
				}

				r.Flags	|= ResourceFlags.Dependable;

				//execution.PayForForever(execution.Net.EntityLength + r.Length);
			}

			if(Changes.HasFlag(ResourceChanges.Recursive))
			{
				if(r.Outbounds != null)
				{
					foreach(var i in r.Outbounds.Where(i => i.Type == ResourceLinkType.Organizational))
					{
						execute(i.Destination);
					}
				}
			} 

			execution.DecreaseEnergyRating(User);
		}

		execute(Resource);
	}
}