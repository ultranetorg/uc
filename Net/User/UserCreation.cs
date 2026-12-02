using System.Numerics;

namespace Uccs.Net;

public class UserCreation : Operation
{
	public PublicKey			Key { get; set; }
	
	public override string		Explanation => $"{nameof(Key)}={Key}";
	
	public override bool IsValid(McvNet net)
	{ 
		return true;
	}

	public override void Read(Reader reader)
	{
		Key = reader.Read<PublicKey>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Key);
	}

	public override void Execute(Execution execution)
	{
		if(User.Key != null)
		{
			Error = AlreadyExists;
			return;
		}

		User.Key = Key;
	}
}
