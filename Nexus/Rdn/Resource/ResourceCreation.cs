namespace Uccs.Rdn;

public class ResourceCreation : RdnOperation
{
	public Ura					Address { get; set; }
	public ResourceChanges		Changes { get; set; }
	public ResourceData			Data { get; set; }

	public override bool		IsValid(McvNet net) =>	Resource.IsNameValid(Address.Resource) &&
														(!Changes.HasFlag(ResourceChanges.SetData) || Data.Value.Length <= ResourceData.LengthMax) &&
														(Changes == ResourceChanges.None || (Changes.HasFlag(ResourceChanges.SetData) || Changes.HasFlag(ResourceChanges.Dependable)));
	
	public override string		Explanation => $"{Address}, [{Changes.ToFlagsString()}]{(Data == null ? null : ", Data=" + Data)}";

	public ResourceCreation()
	{
	}

	public ResourceCreation(Ura resource, ResourceData data, bool dependable)
	{
		Address = resource;
		Data = data;

		if(Data != null)	Changes |= ResourceChanges.SetData;
		if(dependable)		Changes |= ResourceChanges.Dependable;
	}

	public override void Read(Reader reader)
	{
		Address	= reader.Read<Ura>();
		Changes	= (ResourceChanges)reader.ReadByte();

		if(Changes.HasFlag(ResourceChanges.SetData))	Data = reader.Read<ResourceData>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Address);
		writer.Write((byte)Changes);

		if(Changes.HasFlag(ResourceChanges.SetData))	writer.Write(Data);
	}

	public override void Execute(RdnExecution execution)
	{
		if(!RequireDomainAccess(execution, Address.Domain, out var d))
			return;

		var r = execution.Resources.Find(d, Address);
				
		if(r != null)
		{
			Error = AlreadyExists;
			return;
		}

		r = execution.Resources.Affect(d, Address);

		if(Changes.HasFlag(ResourceChanges.SetData))
		{
			UpdateReleasesIfRexInvolved(r.Data, Data, execution);

			r.Data = Data;
			r.Flags |= ResourceFlags.Data;
			r.Updated = execution.Time;
		}

		if(Changes.HasFlag(ResourceChanges.Dependable))
		{
			r.Flags	|= ResourceFlags.Dependable;
		}


		execution.ResourceNames.Register(Address.Domain, Address.Resource, r.Id);
		
		d = execution.Domains.Affect(d.Id);
		execution.Allocate(User, d, execution.Net.EntityLength + r.DataLength, ref Error);		if(Error != null) return;
		execution.DecreaseEnergyRating(User);
	}
}