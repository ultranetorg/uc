using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace Uccs.Net;

public class User : ITableEntry<AutoId>, IBinarySerializable, IEnergyHolder, ISpacetimeHolder, IAssetHolder
{
	public const int		NameLengthMinimum = 1;
	public const int		NameLengthMaximum = 32;
	public const int		FreeNameLengthMinimum = 10;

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
	public int				EnergyRatingDay { get; set; }
	public AssetAmount[]	Assets { get; set; }

	public bool				Deleted { get; set; }
	Mcv						Mcv;

	public int				Rank => TotalMemberships == 0 ? 0 : TotalUptime / TotalMemberships;
	static readonly Regex	NameRegex = new ("^[a-z0-9_]+$", RegexOptions.Compiled);

	public static bool		IsFirstNameValid(string name) => name.Length is >= FreeNameLengthMinimum and <= NameLengthMaximum && NameRegex.Match(name).Success;
	public static bool		IsNameValid(string name) => name.Length is >= NameLengthMinimum and <= NameLengthMaximum && NameRegex.Match(name).Success;
	public static byte[]	NameToBytes(string name) => Encoding.ASCII.GetBytes(name);
	public static string	BytesToName(byte[] bytes) => Encoding.ASCII.GetString(bytes); 

	public override string ToString()
	{
		return $"{Name}, {Id}, {Key}, {nameof(LastNonce)}={LastNonce}, {nameof(TotalUptime)}={TotalUptime}, {nameof(TotalMemberships)}={TotalMemberships}";
	}

	public int GetEnergyRating(Time time)
	{
		if(time.Days > EnergyRatingDay)
		{
			return 0;
		}

		return EnergyRating;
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
