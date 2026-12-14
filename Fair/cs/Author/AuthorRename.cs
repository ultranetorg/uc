using System.Text.RegularExpressions;

namespace Uccs.Fair;

public class AuthorRenaming : FairOperation
{
	public AutoId				Author { get; set; }
	public string				Name { get; set; }

	public override string		Explanation => $"{Author}, {Name}";

	public override bool		IsValid(McvNet net) => Uccs.Net.User.IsNameValid(Name);

	public AuthorRenaming()
	{
	}

	public override void Read(Reader reader)
	{
		Author	= reader.Read<AutoId>();
		Name	= reader.ReadUtf8();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Author);
		writer.WriteUtf8(Name);
	}

	public override void Execute(FairExecution execution)
	{
		if(!CanAccessAuthor(execution, Author, out var a, ref Error))
			return;

		var e = execution.Names.Find(Name);

		if(e != null)
		{
			Error = NotAvailable;
			return;
		}

		a = execution.Authors.Affect(Author);

		if(a.Name != null)
		{
			execution.Names.Unregister(a.Name);
			execution.Free(a, a, execution.Net.EntityLength);
		}

		if(Name != null)
		{
			execution.Names.Register(Name, EntityTextField.AuthorName, a.Id);
			execution.Allocate(a, a, execution.Net.EntityLength, ref Error);		if(Error != null) return;
		}
		
		a.Name = Name;	
		
		execution.DecreaseEnergyRating(a);
	}
}
