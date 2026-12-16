using System.Collections.Immutable;
using System.Text;

namespace Uccs.Fair;

public enum Token : uint
{
	None, 
	AgeRating,
	Architecture,
	Art,
	Audio,
	Author,
	Authority,
	Book,
	Codec,
	Country,
	Cover,
	CPU,
	Credit,
	Date,
	Description,
	DescriptionMaximal,
	DescriptionMinimal,
	Developer,
	Distribution,
	Distributive,
	Duration,
	Episode,
	Episodes,
	EULA,
	Format,
	Genre,
	GPU,
	Hardware,
	Hash,
	HashType,
	HashValue,
	HDD,
	Id,
	Input,
	Interface,
	ISBN,
	Language,
	LicenseType,
	LicensingDetailsUrl,
	Localization,
	Logo,
	Metadata,
	Minimal,
	Mode,
	Name,
	NPU,
	Number,
	OfficialReleaseDate,
	OfficialReleaseYear,
	OriginalCover,
	OriginalLanguage,
	OriginalPoster,
	OriginalTitle,
	OS,
	Pages,
	Platform,
	Poster,
	Price,
	Print,
	Publisher,
	RAM,
	Realization,
	Recommended,
	Release,
	Requirements,
	Resolution,
	Screenshot,
	Season,
	Series,
	Software,
	Source,
	Still,
	Studio,
	Subtitle,
	Tags,
	Title,
	Total,
	Type,
	UILanguages,
	URI,
	Value,
	Version,
	Video,
	VideoType,
}

public enum FieldType : int
{
	None, 
	Integer,
	Float,

	TextUtf8, /// Multi-line
	StringUtf8, /// Single-line
	StringAnsi, /// Single-line
	URI,
	LanguageCode, /// two letter code
	License,
	DistributionType, /// installable, zip, webapp  ...
	Money,
	Date,
	Platform,
	OS,
	CPUArchitecture,
	Hash, /// SHA256, MD5, ...


	FileId,
	URL,
	/// Must go before any file-like types
	//Image,
	//ImagePng,
	//ImageJpg,
}

[Flags]
public enum FieldFlag
{
	None, 
	Optional		= 0b000_0001, 
	Multi			= 0b000_0010,
	Tree			= 0b000_0100, // Has nested elements of the same type
	ThisOrAnother	= 0b000_1000 /// Single selection
}

public class Field
{
	public Token			Name { get; protected set; }
	public FieldType		Type { get; protected set; }
	public FieldFlag		Flags { get; protected set; }
	public Field[]			Fields { get; protected set; }
	public long?			Length { get; protected set; }

	public Field(Token name, Field[] fields = null) : this(name, FieldType.None, FieldFlag.None, null, fields)
	{
	}

	public Field(Token name, FieldType type = FieldType.None, FieldFlag flags = FieldFlag.None, long? length = null, Field[] fields = null)
	{
		Name = name;
		Type = type;
		Fields = fields;
		Flags = flags;
		Length = length;
	}

	public bool HasChildren => Fields != null || Flags.HasFlag(FieldFlag.Tree);

	/// A declaration of a nested element: one of own Fields or, for a Tree, the field itself (nested elements of the same type)
	public Field FindChild(Token name) => Fields?.FirstOrDefault(i => i.Name == name) ?? (Flags.HasFlag(FieldFlag.Tree) && Name == name ? this : null);
}

public class FieldValue : IBinarySerializable
{
	public Token				Name { get; set; }
	public byte[]				Value { get; set; }
	public FieldValue[]			Fields { get; set; }
	
	public const int			ValueLengthMaximum = Transaction.LengthMaximum;
	public int					Size => (Value?.Length ?? 0) + Fields.Sum(i => i.Size);
	public string				AsUtf8 => Encoding.UTF8.GetString(Value);

	public AutoId AsAutoId
	{
		get
		{
			var a = new AutoId();
			
			using var reader = new Reader(Value);
			a.Read(reader);
			
			return a;
		}
	}

	public FieldValue()
	{
	}

	public FieldValue(Token name)
	{
		Name = name;
	}

	public FieldValue(Token name, string value) : this(name)
	{
		Name	= name;
		Value	= Encoding.UTF8.GetBytes(value);
		Fields	= [];
	}

	public FieldValue(Token name, byte[] value, byte _ = default) : this(name)
	{
		Name	= name;
		Value	= value;
		Fields	= [];
	}

	public FieldValue(Token name, int value) : this(name, BitConverter.GetBytes(value))
	{
	}

	public FieldValue(Token name, FieldValue[] fields) : this(name)
	{
		Name = name;
		Fields = fields;
	}

	public FieldValue(Token name, byte[] value, FieldValue[] fields) : this(name)
	{
		Name = name;
		Value = value;
		Fields = fields;
	}

	public FieldValue(Token name, string value, FieldValue[] fields) : this(name)
	{
		Name	= name;
		Value	= Encoding.UTF8.GetBytes(value);
		Fields	= fields;
	}

	public bool IsValid(McvNet net)
	{
		if(Value != null && (Value.Length < 1 || Value.Length > FieldValue.ValueLengthMaximum))
			return false;

		return Fields.All(i => i.IsValid(net));
	}

	public void Read(Reader reader)
	{
		Name	= reader.Read<Token>();
		Value	= reader.ReadBytes();
		Fields	= reader.ReadArray<FieldValue>();
	}

	public void Write(Writer writer)
	{
		writer.Write(Name);
		writer.WriteBytes(Value);
		writer.Write(Fields);
	}

	public static byte[] Parse(FieldType type, string value)
	{ 
		return type switch
		{
			FieldType.Float => BitConverter.GetBytes(float.Parse(value)),
			FieldType.Integer => BitConverter.GetBytes(int.Parse(value)),

			FieldType.TextUtf8 or
			FieldType.StringUtf8 => Encoding.UTF8.GetBytes(value),

			FieldType.LanguageCode when value.Length == 2 => Encoding.ASCII.GetBytes(value.ToUpperInvariant()),

			FieldType.FileId => AutoId.Parse(value).Raw,

			_ => throw new ArgumentException("Unknown ProductFieldType")
		};
	}
}

public class ProductVersion  : IBinarySerializable
{
	public FieldValue[]		Fields { get; set; }
	public int				Id { get; set; }
	public int				Refs { get; set; }

	public int				Size => Fields.Sum(i => i.Size);

	public override string ToString()
	{
		return $"Fields={Fields.Length}, Version={Id}, Refs={Refs}";
	}

	public void Read(Reader reader)
	{
		Fields	= reader.ReadArray<FieldValue>();
		Id		= reader.Read7BitEncodedInt();
		Refs	= reader.Read7BitEncodedInt();
	}

	public void Write(Writer writer)
	{
		writer.Write(Fields);
		writer.Write7BitEncodedInt(Id);
		writer.Write7BitEncodedInt(Refs);
	}

	public FieldValue Find(Func<FieldValue, bool> action)
	{
		FieldValue go(FieldValue[] fields)
		{
			foreach(var i in fields)
			{
				if(action(i))
					return i;

				go(i.Fields);
			}

			return null;
		}

		return go(Fields);
	}

	public FieldValue Find(Field[] definition, Func<Field, FieldValue, bool> action, ref string error)
	{
		FieldValue go(Field parent, FieldValue[] fields, out string error)
		{
			error = null;

			foreach(var i in fields)
			{
				var d = parent == null ? definition.FirstOrDefault(j => j.Name == i.Name) : parent.FindChild(i.Name);

				if(d != null)
				{
					if(action(d, i))
						return i;

					if(d.HasChildren)
					{
						var r = go(d, i.Fields, out error);

						if(r != null) 
							return r;

						if(error != null) 
							return null;
					}
				}
				else
				{
					error = Operation.InvalidField;
					return null;
				}
			}

			return null;
		}

		return go(null, Fields, out error);
	}

	public void ForEach(Action<FieldValue> action)
	{
		void go(FieldValue[] fields)
		{
			foreach(var i in fields)
			{
				action(i);

				go(i.Fields);
			}
		}

		go(Fields);
	}

	public void ForEach(Field[] definition, Action<Field, FieldValue> action)
	{
		void go(Field parent, FieldValue[] fields)
		{
			foreach(var i in fields)
			{
				var d = parent == null ? definition.FirstOrDefault(j => j.Name == i.Name) : parent.FindChild(i.Name);

				if(d != null)
				{
					action(d, i);

					if(d.HasChildren)
						go(d, i.Fields);
				}
			}
		}

		go(null, Fields);
	}
}

public partial class Product : IBinarySerializable, ITableEntry<AutoId>
{
	public AutoId					Id { get; set; }
	public AutoId					Author { get; set; }
	public string					Name { get; set; }
	public string					Title { get; set; }
	public ProductType				Type { get; set; }
	public ProductVersion[]			Versions { get; set; }
	public Time						Updated { get; set; }
	public ImmutableList<AutoId>	Publications { get; set; }

	public int						Length => Versions.Sum(i => i.Size); /// Data.Type.Length + Data.ContentType.Length  - not fully precise

	public bool						Deleted { get; set; }
	FairMcv							Mcv;

	public Product()
	{
	}

	public Product(FairMcv mcv)
	{
		Mcv = mcv;
	}

	public override string ToString()
	{
		return $"{Id}, Author={Author}, Versions={Versions.Length}";
	}

	public object Clone()
	{
		return	new Product(Mcv)
				{
					Id = Id,
					Author = Author,
					Name = Name,
					Title = Title,
					Type = Type,
					Versions = Versions,
					Updated = Updated,
					Publications = Publications,
				};
	}

	public void ReadMain(Reader reader)
	{
		Read(reader);
	}

	public void WriteMain(Writer writer)
	{
		Write(writer);
	}

	public void Cleanup(Round lastInCommit)
	{
	}

	public void Write(Writer writer)
	{
		writer.Write(Id);
		writer.Write(Author);
		writer.WriteASCII(Name);
		writer.WriteUtf8(Title);
		writer.Write(Type);
		writer.Write(Updated);
		writer.Write(Versions);
		writer.Write(Publications);
	}

	public void Read(Reader reader)
	{
		Id				= reader.Read<AutoId>();
		Author			= reader.Read<AutoId>();
		Name			= reader.ReadASCII();
		Title			= reader.ReadUtf8();
		Type			= reader.Read<ProductType>();
		Updated			= reader.Read<Time>();
		Versions		= reader.ReadArray<ProductVersion>();
		Publications	= reader.ReadImmutableList<AutoId>();
	}
}
