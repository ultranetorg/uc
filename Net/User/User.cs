using System.Globalization;
using System.Numerics;
using System.Text;
using System.Text.RegularExpressions;

namespace Uccs.Net;

public interface IHolder
{
	bool		IsPermitted(Execution executions, Type operation, AutoId signer);
}

public interface IExpirable
{
	short	Expiration { get; set; }

	bool IsExpired(Time time) 
	{
		return time.Days > Expiration;
	}

	bool CanRenew(Time time, Time duration)
	{
		return Expiration + duration.Days - time.Days < Time.FromYears(Mcv.EntityRentYearsMax).Days;
	}

	public void WriteExpirable(Writer writer)
	{
		writer.Write(Expiration);
	}

	public void ReadExpirable(Reader reader)
	{
		Expiration  = reader.ReadInt16();
	}

	public void Copy(IExpirable a)
	{ 
		a.Expiration = Expiration;
	}
}

public interface ISpacetimeHolder : IHolder, IAssetHolder
{
	bool		Free { get; set; }

	public void WriteSpacetimeHolder(Writer writer)
	{
		writer.Write(Free);
	}

	public void ReadSpacetimeHolder(Reader reader)
	{
		Free = reader.ReadBoolean();
	}

	public void Copy(ISpacetimeHolder a)
	{ 
		a.Free = Free;
	}
}

public interface ISpaceConsumer : IExpirable
{
	long		Space { get; set; }

	public void WriteSpaceConsumer(Writer writer)
	{
		writer.Write7BitEncodedInt64(Space);
		writer.Write(Expiration);
	}

	public void ReadSpaceConsumer(Reader reader)
	{
		Space	 	= reader.Read7BitEncodedInt64();
		Expiration 	= reader.ReadInt16();
	}

	public void Copy(ISpaceConsumer a)
	{ 
		a.Space			= Space;
		a.Expiration	= Expiration;
	}
}

public interface IEnergyHolder : IHolder
{
	int			EnergyRating { get; set; }

	public void Copy(IEnergyHolder a)
	{ 
		a.EnergyRating = EnergyRating;
	}

	public void WriteEnergyHolder(Writer writer)
	{
		writer.Write7BitEncodedInt(EnergyRating);
	}

	public void ReadEnergyHolder(Reader reader)
	{
		EnergyRating = reader.Read7BitEncodedInt();
	}
}

public class User : ITableEntry<AutoId>, IBinarySerializable, IEnergyHolder, ISpacetimeHolder, IAssetHolder
{
	public const int		NameLengthMin = 1;
	public const int		FreeNameLengthMin = 10;
	public const int		NameLengthMax = 32;

	public AutoId			Id { get; set; }
	public string			Name { get; set; }
	public PublicKey		Key { get; set; }
	//public Permission[]		Permissions { get; set; }
	public int				LastNonce { get; set; } = -1;
	public int				LastOutworld { get; set; } = -1;
	public int				TotalUptime { get; set; }
	public int				TotalMemberships { get; set; }
	
	public bool				Free { get; set; }
	public int				EnergyRating { get; set; }
	public AssetAmount[]	Assets { get; set; }

	public bool				Deleted { get; set; }
	Mcv						Mcv;

	public int				Rank => TotalMemberships == 0 ? 0 : TotalUptime / TotalMemberships;
	static readonly Regex	NameRegex = new ("^[a-z0-9_]+$", RegexOptions.Compiled);

	public static bool		IsFirstNameValid(string name) => name.Length is >= FreeNameLengthMin and <= NameLengthMax && NameRegex.Match(name).Success;
	public static bool		IsNameValid(string name) => name.Length is >= NameLengthMin and <= NameLengthMax && NameRegex.Match(name).Success;
	public static byte[]	NameToBytes(string name) => Encoding.ASCII.GetBytes(name);
	public static string	BytesToName(byte[] bytes) => Encoding.ASCII.GetString(bytes); 

	public override string ToString()
	{
		return $"{Name}, {Id}, {Key}, {nameof(LastNonce)}={LastNonce}, {nameof(TotalUptime)}={TotalUptime}, {nameof(TotalMemberships)}={TotalMemberships}";
	}

	public static long ParseSpacetime(string t)
	{
		t = t.Replace(" ", null).Replace("\t", null).ToUpper();

		if(t.EndsWith("BD")) return long.Parse(t.Substring(0, t.Length - 2), NumberStyles.AllowThousands);
		if(t.EndsWith("BW")) return long.Parse(t.Substring(0, t.Length - 2), NumberStyles.AllowThousands) * 7;
		if(t.EndsWith("BM")) return long.Parse(t.Substring(0, t.Length - 2), NumberStyles.AllowThousands) * 30;
		if(t.EndsWith("BY")) return long.Parse(t.Substring(0, t.Length - 2), NumberStyles.AllowThousands) * 365;

		return long.Parse(t, NumberStyles.AllowThousands);
	}

	public bool IsPermitted(Execution executions, Type operation, AutoId signer)
	{
		return Id == signer;
		//return Permissions.Any(i => (i.Operations.Length == 0 || i.Operations.Contains(operation)) && i.Users.Contains(signer));
	}

	public virtual void Write(Writer writer)
	{
		writer.Write(Id);
		writer.WriteASCII(Name);
		writer.Write(Key);
		writer.Write7BitEncodedInt(LastNonce);
		writer.Write7BitEncodedInt(LastOutworld);
		writer.Write7BitEncodedInt(TotalUptime);
		writer.Write7BitEncodedInt(TotalMemberships);

		(this as IEnergyHolder).WriteEnergyHolder(writer);
		(this as ISpacetimeHolder).WriteSpacetimeHolder(writer);
		(this as IAssetHolder).WriteAssetHolder(writer);
	}

	public virtual void Read(Reader reader)
	{
		Id					= reader.Read<AutoId>();
		Name				= reader.ReadASCII();
		Key					= reader.Read<PublicKey>();
		LastNonce			= reader.Read7BitEncodedInt();
		LastOutworld		= reader.Read7BitEncodedInt();
		TotalUptime			= reader.Read7BitEncodedInt();
		TotalMemberships	= reader.Read7BitEncodedInt();

		(this as IEnergyHolder).ReadEnergyHolder(reader);
		(this as ISpacetimeHolder).ReadSpacetimeHolder(reader);
		(this as IAssetHolder).ReadAssetHolder(reader);
	}

	public User()
	{
	}

	public User(Mcv mcv)
	{
		Mcv = mcv;
	}

	public virtual object Clone()
	{
		var a = Mcv.Users.Create();

		a.Id					= Id;
		a.Name					= Name;
		a.Key					= Key;
		a.LastNonce				= LastNonce;
		a.LastOutworld			= LastOutworld;
		a.TotalUptime			= TotalUptime;
		a.TotalMemberships		= TotalMemberships;

		(this as IEnergyHolder).Copy(a);
		(this as ISpacetimeHolder).Copy(a);
		(this as IAssetHolder).Copy(a);

		return a;
	}

	public virtual void WriteMain(Writer writer)
	{
		Write(writer);
	}

	public virtual void ReadMain(Reader reader)
	{
		Read(reader);
	}

	public void Cleanup(Round lastInCommit)
	{
	}
}
