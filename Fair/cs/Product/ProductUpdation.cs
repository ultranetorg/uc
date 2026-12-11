using System.Text;

namespace Uccs.Fair;

public class ProductUpdation : FairOperation
{
	public AutoId				Product { get; set; }
	public FieldValue[]			Fields	{ get; set; }

	public override string		Explanation => $"Product={Product}, Fields={Fields.Length}";


	public ProductUpdation()
	{
	}

	public ProductUpdation(AutoId id)
	{
		Product = id;
	}
	
	public override bool IsValid(McvNet net)
	{
		if(Fields.Any(i => !i.IsValid(net)))
			return false;

		return true;
	}

	public override void Read(Reader reader)
	{
		Product	= reader.Read<AutoId>();
		Fields	= reader.ReadArray<FieldValue>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Product);
		writer.Write(Fields);
	}

	public override void Execute(FairExecution execution)
	{
		if(CanAccessProduct(execution, Product, out var a, out var r, ref Error) == false)
			return;

		a = execution.Authors.Affect(a.Id);
		r = execution.Products.Affect(Product);

		var v = new ProductVersion {Fields = Fields};
		var d = Uccs.Fair.Product.FindDeclaration(r.Type);

		if(r.Versions.Any() && r.Versions.Last().Refs == 0)
		{
			r.Versions.Last().ForEach(d, (f, i) =>	{
														if(f.Type == FieldType.FileId)
														{	
															var x = execution.Files.Affect(i.AsAutoId);
															x.Refs--;
	 													}
													});

			execution.Free(a, a, r.Versions.Last().Size);

			v.Id = r.Versions.Last().Id;
			r.Versions = [..r.Versions[..^1], v];
		}
		else
		{	
			v.Id = r.Versions.Length == 0 ? 0 : (r.Versions.Last().Id + 1);
			r.Versions = [..r.Versions, v];
		}

		var f = v.Find(d, (f, i) =>	{
										if(f.Type == FieldType.FileId)
										{	
											if(!CanAccessFile(execution, i.AsAutoId, new EntityAddress((byte)FairTable.Author, a.Id), out var x, ref Error))
												return true;
	
											x = execution.Files.Affect(x.Id);
											x.Refs++;
	 									}
	
										return false;
									}, 
									ref Error);

		if(Error != null) /// Unknown field found
			return;
		
		if(f != null) /// File not found
		{
			Error = NotFound;
			return;
		}

		execution.Allocate(a, a, v.Size, ref Error);		if(Error != null) return;

		foreach(var p in r.Publications)
		{
			var s = execution.Stores.Affect(execution.Publications.Find(p).Store);
				
			if(!s.ChangedPublications.Contains(p))
				s.ChangedPublications = [..s.ChangedPublications, p];
		}

		r.Updated = execution.Time;

		execution.DecreaseEnergyRating(a);
	}
}