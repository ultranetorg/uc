using System.Text;

namespace Uccs.Net;

public class AssetCreation : Operation
{
	public string			Name { get; set; }
	public string			Units { get; set; }
	public PublicKey		Key { get; set; }
	public byte[]			Signature { get; set; }

	public override string	Explanation => $"{nameof(Key)}={Key}, {nameof(Name)}={Name}, {nameof(Signature)}={Signature.ToHex()}, {nameof(Units)}={Units}";
	
	public AssetCreation()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return Asset.IsNameValid(Name) && Asset.IsUnitValid(Units);
	}

	public override void Read(Reader reader)
	{
		Name		= reader.ReadASCII();
		Units		= reader.ReadASCII();
		Key			= reader.Read<PublicKey>();
		Signature	= reader.ReadBytes();
	}

	public override void Write(Writer writer)
	{
		writer.WriteASCII(Name);
		writer.WriteASCII(Units);
		writer.Write(Key);
		writer.WriteBytes(Signature);
	}

	public override void Execute(Execution execution)
	{
		if(!User.IsPermitted(execution, GetType(), User.Id))
		{
			Error = Denied;
			return;
		}

		var a = execution.Assets.Find(new StringId(Name));

		if(a != null)
		{
			Error = AlreadyExists;
			return;
		}

		if(!Cryptography.Iccp.Verify(Key, Cryptography.Hash(Encoding.ASCII.GetBytes(Asset.FormatAddress(execution.Net.Address, Name))), Signature))
		{
			Error = InvalidSignature;
			return;
		}

		a = execution.Assets.Create(Name);

		a.Owner		= User.Id;
		a.Units		= Units;
		a.Key		= Key;

		var f = Execution.ToBD(execution.Net.EntityLength, Mcv.Forever);

		execution.AffectBalance(User, Asset.Spacetime,  -f, ref Error);
	}
}
