namespace Uccs.Fair;

public class AuthorRenewal : FairOperation
{
	public AutoId				AuthorId { get; set; }
	public byte					Years { get; set; }

	public override string		Explanation => $"{AuthorId}, {Years}";
	
	public AuthorRenewal()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		if(Years < Mcv.EntityRentYearsMin || Years > Mcv.EntityRentYearsMax)
			return false;

		return true;
	}

	public override void Read(Reader reader)
	{
		AuthorId	= reader.Read<AutoId>();
		Years		= reader.ReadByte();
	}

	public override void Write(Writer writer)
	{
		writer.Write(AuthorId);
		writer.Write(Years);
	}

	public override void Execute(FairExecution execution)
	{
		if(!CanAccessAuthor(execution, AuthorId, out var a, ref Error))
			return;
		
		a = execution.Authors.Affect(AuthorId);

		if(!(a as ISpaceConsumer).CanRenew(execution.Time, Time.FromYears(Years)))
		{
			Error = NotAvailable;
			return;
		}

		execution.DecreaseEnergyRating(a);
		execution.Prolong(a, a, Time.FromYears(Years), ref Error);
	}
}

public class PublisherLimitsUpdation : FairOperation
{
	public AutoId				Author { get; set; }
	public AutoId				Store { get; set; }
	public AssetAmount[]		PaymentLimits { get; set; }
	public long					SpacetimeLimit { get; set; }

	public override string		Explanation => $"{nameof(Author)}={Author}, {nameof(Store)}={Store}, {nameof(PaymentLimits)}={{{PaymentLimits.Length}}}, {nameof(SpacetimeLimit)}={SpacetimeLimit}";
	
	public PublisherLimitsUpdation()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return true;
	}

	public override void Read(Reader reader)
	{
		Author			= reader.Read<AutoId>();
		Store			= reader.Read<AutoId>();
		PaymentLimits	= reader.ReadArray<AssetAmount>();
		SpacetimeLimit	= reader.Read7BitEncodedInt64();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Author);
		writer.Write(Store);
		writer.Write(PaymentLimits);
		writer.Write7BitEncodedInt64(SpacetimeLimit);
	}

	public override void Execute(FairExecution execution)
	{
		if(!CanAccessAuthor(execution, Author, out var a, ref Error))
			return;

		if(!StoreExists(execution, Store, out var s, ref Error))
			return;
		
		s = execution.Stores.Affect(s.Id);

		var i = Array.FindIndex(s.Publishers, i => i.Author == a.Id);

		if(i == -1)
		{
			Error = NotFound;
			return;
		}

		s.Publishers = [..s.Publishers];
		var b = s.Publishers[i] = s.Publishers[i].Clone(); 

		b.PaymentLimits = PaymentLimits;
		b.SpacetimeLimit = SpacetimeLimit;

		a = execution.Authors.Affect(a.Id);
		execution.DecreaseEnergyRating(a);
	}
}

public class AuthorOwnerAddition : FairOperation
{
	public AutoId				AuthorId { get; set; }
	public AutoId				Owner { get; set; }

	public override string		Explanation => $"{AuthorId}, {Owner}";
	
	public AuthorOwnerAddition()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return true;
	}

	public override void Read(Reader reader)
	{
		AuthorId	= reader.Read<AutoId>();
		Owner		= reader.Read<AutoId>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(AuthorId);
		writer.Write(Owner);
	}

	public override void Execute(FairExecution execution)
	{
		if(!CanAccessAuthor(execution, AuthorId, out var a, ref Error))
			return;
		
		a = execution.Authors.Affect(AuthorId);

		if(!UserExists(execution, Owner, out var x, ref Error))
			return;

		a.Owners = [..a.Owners, x.Id];

		execution.DecreaseEnergyRating(a);
	}
}

public class AuthorOwnerRemoval : FairOperation
{
	public AutoId				AuthorId { get; set; }
	public AutoId				Owner { get; set; }

	public override string		Explanation => $"{AuthorId}, {Owner}";
	
	public AuthorOwnerRemoval()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return true;
	}

	public override void Read(Reader reader)
	{
		AuthorId	= reader.Read<AutoId>();
		Owner		= reader.Read<AutoId>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(AuthorId);
		writer.Write(Owner);
	}

	public override void Execute(FairExecution execution)
	{
		if(!CanAccessAuthor(execution, AuthorId, out var a, ref Error))
			return;
		
		a = execution.Authors.Affect(AuthorId);

		if(a.Owners.Length == 1)
		{
			Error = AtLeastOneOwnerRequired;
			return;
		}

		if(!UserExists(execution, Owner, out var x, ref Error))
			return;

		a.Owners = a.Owners.Remove(x.Id);

		execution.DecreaseEnergyRating(a);
	}
}
