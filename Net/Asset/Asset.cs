using System.Numerics;
using System.Text.RegularExpressions;

namespace Uccs.Net;

public class AssetAmount : IBinarySerializable
{
	public BigInteger	Amount { get; set; }
	public string		Name { get; set; }
	public string		Unit { get; set; }

	public AssetAmount()
	{
	}

	public AssetAmount(string name, BigInteger amount, string unit = null)
	{
		Name = name;
		Amount = amount;
		Unit = unit;
	}

	public override string ToString()
	{
		return $"{Amount}{Name}{(Unit != null ? ':' : null)}{(Unit != null ? Unit : null)}";
	}

	public static AssetAmount Parse(string text)
	{
		int x = 0;

		for(int i=0; i<text.Length; i++)
		{
			if(text[i] < '0' || text[i] > '9')
			{
				x = i;
				break;
			}
		}
		
		if(x == -1 || x == 0 || x == text.Length-1)
			throw new FormatException();

		var y = text.IndexOf(':', x);

		var name = y == -1 ? text[x..] : text[x..y]; 

		if(!Asset.IsNameValid(name))
			throw new FormatException();

		return	new AssetAmount
				{
					Amount = BigInteger.Parse(text.AsSpan(0, x)), 
					Name = name, 
					Unit = y != -1 ? text[(y + 1)..] : null
				};
	}

	public bool IsValid()
	{
		return Asset.IsNameValid(Name);
	}

	public void Read(Reader reader)
	{
		Name = reader.ReadASCII();
		Amount = reader.ReadBigInteger();
	}

	public void Write(Writer writer)
	{
		writer.WriteASCII(Name);
		writer.Write(Amount);
	}
}

public interface IAssetHolder : IHolder
{
	AssetAmount[]		Balances { get; set; }

	public BigInteger GetBalance(string name)
	{
		var b = Balances.FirstOrDefault(i => i.Name == name);

		if(b == null)
			return 0;
		else
			return b.Amount;
	}

	public void Copy(IAssetHolder to)
	{ 
		to.Balances = Balances;
	}

	public void WriteAssetHolder(Writer writer)
	{
		writer.Write(Balances);
	}

	public void ReadAssetHolder(Reader reader)
	{
		Balances = reader.ReadArray<AssetAmount>();
	}
}

public class Asset : IBinarySerializable, ITableEntry<StringId>, IAssetHolder
{
	public StringId			Id { get; set; }
	public AutoId			Owner { get; set; }
	public string			Units { get; set; }
	public PublicKey		Key { get; set; }
	
	public bool				Deleted { get; set; }
	public AssetAmount[]	Balances { get; set; }

	public const string		Spacetime = "spacetime";
	public const int		LengthMinimum = 1;
	public const int		LengthMaximum = 32;
	static readonly Regex	NameRegex = new ($@"^[a-z0-9]+$", RegexOptions.Compiled);
	static readonly Regex	UnitRegex = new ($@"^[a-zA-Z0-9]+$", RegexOptions.Compiled);

	public string			Address => FormatAddress(Mcv.Net.Address, Id.Text);
	public static string	FormatAddress(string net, string name) => $"{net}/{name})";

	Mcv						Mcv;

	public Asset()
	{
	}

	public Asset(Mcv mcv)
	{
		Mcv = mcv;
	}

	public override string ToString()
	{
		return $"{Id}, {nameof(Owner)}={Owner}, {nameof(Units)}={Units}, {nameof(Key)}={Key}";
	}

	public static bool IsNameValid(string name)
	{
		return	!string.IsNullOrWhiteSpace(name) &&
				name.Length is >= LengthMinimum and <= LengthMaximum &&
				NameRegex.Match(name).Success;
	}

	public static bool IsUnitValid(string name)
	{
		return	!string.IsNullOrWhiteSpace(name) &&
				name.Length is >= LengthMinimum and <= LengthMaximum &&
				UnitRegex.Match(name).Success;
	}

	public bool IsPermitted(Execution executions, Type operation, AutoId signer)
	{
		return signer == Owner;
	}

	public void ReadMain(Reader reader)
	{
		Owner	= reader.Read<AutoId>();
		Key		= reader.Read<PublicKey>();
		Units	= reader.ReadASCII();

		(this as IAssetHolder).ReadAssetHolder(reader);
	}

	public void WriteMain(Writer writer)
	{
		writer.Write(Owner);
		writer.Write(Key);
		writer.WriteASCII(Units);

		(this as IAssetHolder).WriteAssetHolder(writer);
	}

	public void Write(Writer writer)
	{
		writer.Write(Id);
		WriteMain(writer);
	}

	public void Read(Reader reader)
	{
		Id	= reader.Read<StringId>();
		ReadMain(reader);
	}

	public object Clone()
	{
		var a = new Asset(Mcv)
				{	
					Id		= Id,
					Owner	= Owner,
					Key		= Key,
					Units	= Units,
				};

		(this as IAssetHolder).Copy(a);

		return a;
	}

	public void Cleanup(Round lastInCommit)
	{
	}
}
