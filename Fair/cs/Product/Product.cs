using System.Text;

namespace Uccs.Fair;

public enum Token : uint
{
	None, 
	Architecture,
	Art,
	CPU,
	Date,
	Description,
	DescriptionMaximal,
	DescriptionMinimal,
	Distribution,
	Distributive,
	Source,
	EULA,
	GPU,
	Hardware,
	Hash,
	HashType,
	HashValue,
	HDD,
	Id,
	ISBN,
	Language,
	LicenseType,
	LicensingDetailsUrl,
	Logo,
	Metadata,
	Minimal,
	Name,
	NPU,
	OS,
	Platform,
	Price,
	RAM,
	Recommended,
	Realization,
	Release,
	Requirements,
	Screenshot,
	Slogan,
	Software,
	Tags,
	//Title,
	Type,
	UILanguages,
	URI,
	Value,
	Version,
	Video,
	VideoType,

	/// Appended, not sorted in: the numeric values of the tokens above must not change
	Title,
	OriginalTitle,
	
	Series,
	Number,
	Season,
	Episode,
	Mode,
	Players,
	Input,
	Localization,
	Interface,
	Audio,
	Subtitle,
	Developer,
	ReleaseDate,
	OriginalLanguage,
	Country,
	Genre,
	Duration,
	AgeRating,
	Authority,
	Studio,
	Cast,
	Character,
	Crew,
	Role,
	Author,
	OriginalPoster,
	Poster,
	Still,
	Resolution,
	Codec,
	HDR,
	Format,
	Artist,
	Cover,
	Barcode,
	Label,
	CatalogNumber,
	Track,
	Disc,
	RecordedDate,
	Credit,
	ISRC,
	Lyrics,
	Explicit,
	Pages,
	Preview,
	Publisher

	//Franchise,
	//DRM,
	//ExternalId - ссылки на сторонние библиотеки / магазины, Steam, GOG и т.д.
}

public enum FieldType : int
{
	None, 
	Boolean,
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
	Optional = 0b000_0001, 
	Multi = 0b000_0010,
	ThisOrAnother = 0b000_0100 /// Single selection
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
			FieldType.Boolean => [(byte)(bool.Parse(value) ? 1 : 0)],

			FieldType.Float or
			FieldType.Integer => BitConverter.GetBytes(float.Parse(value)),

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

	public FieldValue Find(Field[] definition, Func<Field, FieldValue, bool> action, out string error)
	{
		FieldValue go(Field[] defs, FieldValue[] fields, out string error)
		{
			error = null;

			foreach(var i in fields)
			{
				var d = defs.FirstOrDefault(j => j.Name == i.Name);

				if(d != null)
				{
					if(action(d, i))
						return i;
	
					if(d.Fields != null)
					{
						var r = go(d.Fields, i.Fields, out error);
	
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

		return go(definition, Fields, out error);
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
		void go(Field[] defs, FieldValue[] fields)
		{
			foreach(var i in fields)
			{
				var d = defs.FirstOrDefault(j => j.Name == i.Name);

				if(d != null)
				{
					action(d, i);
	
					go(d.Fields, i.Fields);
				}
			}
		}

		go(definition, Fields);
	}
}

public class Product : IBinarySerializable, ITableEntry<AutoId>
{
	public AutoId				Id { get; set; }
	public AutoId				Author { get; set; }
	public string				Name { get; set; }
	public string				Title { get; set; }
	public ProductType			Type { get; set; }
	public ProductVersion[]		Versions { get; set; }
	public Time					Updated { get; set; }
	public AutoId[]				Publications { get; set; }

	public int					Length => Versions.Sum(i => i.Size); /// Data.Type.Length + Data.ContentType.Length  - not fully precise

	public bool					Deleted { get; set; }
	FairMcv						Mcv;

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
		Publications	= reader.ReadArray<AutoId>();
	}
}

public static class ProductDefinition
{
	public static Field[] Find(ProductType type) => type switch
	{
		ProductType.Software => Software,
		ProductType.Game => Game,
		ProductType.Movie => Video,
		ProductType.Music => Music,
		ProductType.Book => Book,
		_ => throw new IntegrityException()
	};

	public static FieldValue[] Parse(Field[] definition, string text)
	{
		var x = new Xon(text);

		FieldValue[] parse(Field[] definition, List<Xon> nodes)
		{
			var a = new List<FieldValue>();

			foreach(var i in nodes)
			{
				var t = Enum.Parse<Token>(i.Name);
				var d = definition.First(j => j.Name.ToString() == i.Name);

				a.Add(new FieldValue(t, d.Type != FieldType.None ? FieldValue.Parse(d.Type, i.Get<string>()) : null, parse(d.Fields, i.Nodes)));
			}

			return a.ToArray();
		}

		return parse(definition, x.Nodes);
	}

	static Field Metadata() => new(Token.Metadata, [new(Token.Version, FieldType.StringUtf8, length: 16)]);

	static Field Lang() => new(Token.Language, FieldType.LanguageCode, length: 8);

	static Field Localized(Token name, FieldFlag flags, long length = int.MaxValue, FieldType type = FieldType.TextUtf8)
		=> new(name, flags: flags, fields: [Lang(), new(Token.Value, type, length: length)]);

	static Field Titles() => Localized(Token.Title, FieldFlag.Optional | FieldFlag.Multi, 256, FieldType.StringUtf8);

	static Field Uri(FieldFlag flag = FieldFlag.None) => new(Token.URI, FieldType.URI, flag, length: 1024);

	/// an author, a studio, a developer, a publisher, an artist: a name and a page on the site, if there is one
	static Field Party(Token name, FieldFlag flags)
		=> new(name, flags: flags, fields: [
												new (Token.Name,    FieldType.StringUtf8, length: 256),
												Uri(FieldFlag.Optional),
											]);

	/// eula: add the full text of EULA after the license fields
	static Field[] Common(bool eula = false)
	{
		Field[] fields =
		[
			Metadata(),
			Uri(),
			Localized(Token.DescriptionMinimal, FieldFlag.Multi, 1024),
			Localized(Token.DescriptionMaximal, FieldFlag.Optional|FieldFlag.Multi),
		];

		return !eula ? fields : [.. fields, new(Token.EULA, FieldType.TextUtf8, FieldFlag.Optional, length: 65536)]; /// full text of EULA
	}

	/// an age rating differs from country to country
	static Field AgeRatings()
		=> new(Token.AgeRating, flags: FieldFlag.Optional | FieldFlag.Multi, fields: [
																						new (Token.Authority,   FieldType.StringAnsi, length: 16),
																						new (Token.Value,       FieldType.StringAnsi, length: 16),
																					]);

	/// a person and what they did: crew, credits
	static Field Credits(Token name, FieldFlag flags)
		=> new(name, flags: flags, fields: [
												new (Token.Role,    FieldType.StringAnsi, length: 32),
												new (Token.Name,    FieldType.StringUtf8, length: 256),
												Uri(FieldFlag.Optional),
											]);

	static Field Requirements(FieldFlag flags = FieldFlag.None)
	{
		Field[] requirement() => [
									new (Token.Hardware, flags: FieldFlag.Optional, fields:
									[
										new (Token.CPU,             FieldType.StringAnsi, FieldFlag.Optional),
										new (Token.GPU,             FieldType.StringAnsi, FieldFlag.Optional),
										new (Token.NPU,             FieldType.StringAnsi, FieldFlag.Optional),
										new (Token.RAM,             FieldType.StringAnsi, FieldFlag.Optional),
										new (Token.HDD,             FieldType.StringAnsi, FieldFlag.Optional),
									]),
									new (Token.Software, flags: FieldFlag.Optional, fields:
									[
										new (Token.OS,              FieldType.StringAnsi),
										new (Token.Architecture,    FieldType.StringAnsi, FieldFlag.Optional),
										new (Token.Version,         FieldType.StringAnsi, FieldFlag.Optional),
									]),
								];

		return new(Token.Requirements, flags: flags, fields:
		[
			new (Token.Platform,
			[
				new (Token.Minimal, requirement()),
				new (Token.Recommended, flags: FieldFlag.Optional, fields: requirement()),
			]),
		]);
	}

	static Field Distributive() =>	new(Token.Distributive, flags: FieldFlag.Multi, fields:			/// a form of distribution
									[
										new (Token.Type, FieldType.DistributionType),				/// archive, exe/msi installer, torrent, rdn package etc.
										new (Token.Source, FieldType.URI, flags: FieldFlag.Multi)	/// links
									]);

	static readonly Field[] Software = [
											..Common(true),
											new (Token.LicenseType,			FieldType.StringUtf8,						length: 256),
											new (Token.LicensingDetailsUrl,	FieldType.URL,			FieldFlag.Optional,	length: 256), /// a link to publisher website where various licensing details are described
											new (Token.ReleaseDate,			FieldType.Date),
											new (Token.Price,				FieldType.Money,		FieldFlag.Optional), /// if  a price is fixed
											new (Token.Tags,				FieldType.StringUtf8,	FieldFlag.Optional,	length: 128),
											new (Token.UILanguages, flags : FieldFlag.Optional, fields:
											[
												new (Token.Language, flags: FieldFlag.Multi, type: FieldType.LanguageCode),
											]),
											new (Token.Logo, FieldType.FileId),
											new (Token.Art,
											[
												new (Token.Screenshot, flags: FieldFlag.Multi, fields:
												[
													new (Token.Id, FieldType.FileId),
												]),
												new (Token.Video, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
												[
													Uri(),
												]),
											]),
											new (Token.Release, FieldType.StringUtf8, length: 16, flags: FieldFlag.Multi, fields: /// Any name that describes platform and functionality specifics
											[
												new (Token.Version,  FieldType.StringUtf8, length: 16),
												new (Token.Date,     FieldType.Date),
												Requirements(),
												Distributive(),
											])
											//new (Token.Slogan,    FieldType.StringUtf8, FieldFlag.Optional, length: 128),
											//new (Token.Logo16x16,	FieldType.FileId),
										];

	static readonly Field[] Game = [
											..Common(eula: true),
											new (Token.LicenseType,         FieldType.StringUtf8, length: 256),
											new (Token.LicensingDetailsUrl, FieldType.URL, FieldFlag.Optional, length: 256), /// a link to publisher website where various licensing details are described
											Titles(),
											new (Token.ReleaseDate,  FieldType.Date),
											new (Token.Genre,        FieldType.StringUtf8, FieldFlag.Multi, length: 64),
											new (Token.Mode,         FieldType.StringAnsi, FieldFlag.Multi, length: 32), /// Singleplayer, Multiplayer, Co-op, Split-screen, MMO
											new (Token.Players,      FieldType.Integer, FieldFlag.Optional), /// the maximum
											new (Token.Input,        FieldType.StringAnsi, FieldFlag.Optional|FieldFlag.Multi, length: 32), /// Keyboard+Mouse, Gamepad, Touch, VR
											new (Token.Localization, flags: FieldFlag.Optional, fields:
											[
												new (Token.Interface,  FieldType.LanguageCode, FieldFlag.Multi, length: 8),
												new (Token.Audio,      FieldType.LanguageCode, FieldFlag.Optional|FieldFlag.Multi, length: 8),
												new (Token.Subtitle,   FieldType.LanguageCode, FieldFlag.Optional|FieldFlag.Multi, length: 8),
											]),
											AgeRatings(),
											Party(Token.Developer, FieldFlag.Multi),
											new (Token.Logo,   FieldType.FileId),
											new (Token.Cover,  FieldType.FileId, FieldFlag.Optional),
											new (Token.Art,
											[
												new (Token.Screenshot, flags: FieldFlag.Multi, fields:
												[
													new (Token.Id, FieldType.FileId),
												]),
												new (Token.Video, flags: FieldFlag.Optional|FieldFlag.Multi, fields: /// trailers, gameplay
												[
													Uri(),
												]),
											]),
											new (Token.Release, FieldType.StringUtf8, length: 16, flags: FieldFlag.Multi, fields: /// a platform: Windows x64, Linux, macOS, PS5, Switch
											[
												new (Token.Version,      FieldType.StringUtf8, length: 16),
												new (Token.Date,         FieldType.Date),
												//new (Token.DRM,          FieldType.StringAnsi, FieldFlag.Optional, length: 64), /// Steam, Denuvo, DRM-free
												Requirements(FieldFlag.Optional), /// If released on consoles (PS5 and Switch), the requirements are null
												Distributive()
											]),
											//new (Token.Price,               FieldType.Money, FieldFlag.Optional), /// if a price is fixed
										];

	static Field Actors(FieldFlag flags)
		=> new(Token.Cast, flags: flags, fields: [
													new (Token.Name,        FieldType.StringUtf8, length: 256),
													new (Token.Character,   FieldType.StringUtf8, FieldFlag.Optional, length: 256),
													Uri(FieldFlag.Optional),
												]);

	static readonly Field[] Video = [
											..Common(),
											new (Token.Type, FieldType.StringAnsi, length: 16), /// Movie, Series, Miniseries, Short, Concert, Lecture, Clip
											Titles(),
											new (Token.ReleaseDate,       FieldType.Date), /// Premiere date
											new (Token.OriginalLanguage,  FieldType.LanguageCode,  FieldFlag.Optional, length: 8), /// zxx for a silent film, empty for music video without voice.
											new (Token.Country,           FieldType.StringAnsi,    FieldFlag.Multi, length: 4), /// ISO 3166-1 alpha-2, ISO 3166-3 for former countries (SUHH)
											new (Token.Genre,             FieldType.StringUtf8,    FieldFlag.Multi, length: 64),
											new (Token.Duration,          FieldType.Integer,       FieldFlag.Optional), /// minutes
											AgeRatings(),
											new (Token.OriginalPoster, FieldType.FileId),
											new (Token.Poster, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
											[
												Lang(), /// the language of the lettering
												new (Token.Id, FieldType.FileId),
											]),
											new (Token.Art, flags: FieldFlag.Optional, fields:
											[
												new (Token.Screenshot, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
												[
													new (Token.Id, FieldType.FileId),
												]),
												new (Token.Video, flags: FieldFlag.Optional|FieldFlag.Multi, fields: /// trailers
												[
													Uri(),
												]),
											]),
											new (Token.Episode, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
											[
												new (Token.Season,        FieldType.Integer, FieldFlag.Optional), /// may be absent if there is only one season
												new (Token.Number,        FieldType.Integer),
												new (Token.OriginalTitle, FieldType.StringUtf8, FieldFlag.Optional, length: 256),
												Titles(),
												Localized(Token.DescriptionMaximal, FieldFlag.Optional|FieldFlag.Multi),
												new (Token.Duration,    FieldType.Integer), /// minutes
												new (Token.ReleaseDate, FieldType.Date),
												new (Token.Still,   FieldType.FileId, FieldFlag.Optional),
												//Localized(Token.DescriptionMinimal, FieldFlag.Optional|FieldFlag.Multi, 1024),
												//Actors(FieldFlag.Optional|FieldFlag.Multi), /// guest actors
												//Credits(Token.Crew, FieldFlag.Optional|FieldFlag.Multi), /// if differs from the crew of the series
											]),
											new (Token.Release, FieldType.StringUtf8, length: 64, flags: FieldFlag.Multi, fields: /// LostFilm, WEB-DL 1080p
											[
												new (Token.Season,    FieldType.Integer, FieldFlag.Optional),
												new (Token.Number,    FieldType.Integer),
												new (Token.Date,      FieldType.Date),
												new (Token.Duration,  FieldType.Integer, FieldFlag.Optional), /// minutes, if differs from the original
												new (Token.Video,
												[
													new (Token.Resolution,  FieldType.StringAnsi, length: 16), /// 1920x1080, 2160p
													new (Token.Codec,       FieldType.StringAnsi, length: 16), /// H.264, HEVC, AV1
													//new (Token.HDR,         FieldType.StringAnsi, FieldFlag.Optional, length: 32), /// HDR10, Dolby Vision
												]),
												new (Token.Audio, flags: FieldFlag.Multi, fields:
												[
													new (Token.Type,          FieldType.StringAnsi, length: 16), /// Original, Dub, Voiceover, Commentary
													Lang(),
													new (Token.Author,        FieldType.StringUtf8, FieldFlag.Optional, length: 256), /// a dubbing or voiceover studio, a translator
													new (Token.Format,        FieldType.StringAnsi, length: 32), /// AAC 2.0, AC3 5.1, DTS-HD MA 7.1
												]),
												new (Token.Subtitle, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
												[
													new (Token.Type,          FieldType.StringAnsi, FieldFlag.Optional, length: 16), /// Full, Forced, SDH
													Lang(),
													new (Token.Author,        FieldType.StringUtf8, FieldFlag.Optional, length: 256),
												]),
												new (Token.Distributive, FieldType.URI, FieldFlag.Multi, length: 1024), /// links to video files
											]),
											//Party(Token.Studio, FieldFlag.Optional|FieldFlag.Multi),
											//Actors(FieldFlag.Optional|FieldFlag.Multi),
											//Credits(Token.Crew, FieldFlag.Multi),
										];

	static readonly Field[] Music = [
											..Common(),
											Party(Token.Artist, FieldFlag.Multi),
											Titles(),
											new (Token.Cover,    FieldType.FileId),
											new (Token.Genre,    FieldType.StringUtf8, FieldFlag.Multi, length: 64),
											new (Token.Type,     FieldType.StringAnsi, length: 16), /// Album, EP, Single, Compilation, Soundtrack, Live
											new (Token.Release,  FieldType.StringUtf8, length: 64, flags: FieldFlag.Multi, fields: /// Original, 2011 Remaster, Deluxe Edition, Japan edition
											[
												new (Token.Cover,          FieldType.FileId, FieldFlag.Optional), /// if differs from the cover of the album
												//Localized(Token.DescriptionMinimal, FieldFlag.Optional|FieldFlag.Multi, 1024),
												Localized(Token.DescriptionMaximal, FieldFlag.Optional|FieldFlag.Multi),
												new (Token.Date,           FieldType.Date),
												new (Token.Barcode,        FieldType.StringAnsi, FieldFlag.Optional|FieldFlag.Multi, length: 16), /// UPC/EAN
												new (Token.Label,          FieldType.StringUtf8, FieldFlag.Optional, length: 256),
												new (Token.CatalogNumber,  FieldType.StringUtf8, FieldFlag.Optional, length: 64),
												new (Token.Studio,         FieldType.StringUtf8, FieldFlag.Optional, length: 256),
												new (Token.Track, flags: FieldFlag.Multi, fields:
												[
													new (Token.Disc,              FieldType.Integer),
													new (Token.Number,            FieldType.Integer),
													new (Token.Title,             FieldType.StringUtf8, length: 256),
													new (Token.Duration,          FieldType.Integer), /// seconds
													new (Token.RecordedDate,      FieldType.Date, FieldFlag.Optional),
													Credits(Token.Credit, FieldFlag.Optional|FieldFlag.Multi), /// if differ from the artists of the album
													new (Token.ISRC,              FieldType.StringAnsi, FieldFlag.Optional, length: 15),
													new (Token.OriginalLanguage,  FieldType.LanguageCode, FieldFlag.Optional|FieldFlag.Multi, length: 8), /// empty for instrumental tracks
													Localized(Token.Lyrics, FieldFlag.Optional|FieldFlag.Multi), /// the original and translations
													new (Token.Genre,             FieldType.StringUtf8, FieldFlag.Optional|FieldFlag.Multi, length: 64), /// if differ from the genres of the album
													new (Token.Explicit,          FieldType.Boolean),
												]),
												new (Token.Distributive, FieldType.URI, FieldFlag.Multi, length: 1024), /// links to files
											]),
										];

	static readonly Field[] Book = [
											..Common(),
											Titles(),
											new (Token.OriginalLanguage,    FieldType.LanguageCode, length: 8),
											Party(Token.Author, FieldFlag.Multi),
											new (Token.Series, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
											[
												Localized(Token.Name, FieldFlag.Multi, 256, FieldType.StringUtf8),
												new (Token.Number,  FieldType.StringUtf8, FieldFlag.Optional, length: 16), /// a string: there are "0" (prequel) and "2.5"
											]),
											new (Token.ReleaseDate,         FieldType.Date, FieldFlag.Optional), /// the date of the first publication
											new (Token.Genre,               FieldType.StringUtf8, FieldFlag.Multi, length: 64),
											AgeRatings(),
											new (Token.Cover,               FieldType.FileId),
											new (Token.Release, FieldType.StringUtf8, length: 64, flags: FieldFlag.Multi, fields: /// an edition: a publisher and a year, an audiobook, ...
											[
												new (Token.Type,        FieldType.StringAnsi, length: 16), /// Ebook, Audiobook, Scan
												Lang(), /// the language of the edition, i.e. of the translation
												Credits(Token.Credit,   FieldFlag.Optional|FieldFlag.Multi), /// translator, editor, illustrator, narrator
												new (Token.Publisher,   FieldType.StringUtf8, FieldFlag.Optional, length: 256),
												new (Token.Date,        FieldType.Date, FieldFlag.Optional),
												new (Token.ISBN,        FieldType.StringAnsi, FieldFlag.Optional, length: 13),
												new (Token.Pages,       FieldType.Integer, FieldFlag.Optional),
												new (Token.Duration,    FieldType.Integer, FieldFlag.Optional), /// minutes, audiobooks only
												new (Token.Cover,       FieldType.FileId, FieldFlag.Optional), /// if differs from the cover of the book
												new (Token.Preview,     FieldType.FileId, FieldFlag.Optional),
												new (Token.Distributive, FieldType.URI, FieldFlag.Multi, length: 1024), /// links to files
											]),
										];

	//static Field Franchise() => new(Token.Franchise, flags: FieldFlag.Optional | FieldFlag.Multi, fields: [Localized(Token.Name, FieldFlag.Multi, 256, FieldType.StringUtf8)]);

	//static Field ExternalIds()
	//	=> new(Token.ExternalId, flags: FieldFlag.Optional | FieldFlag.Multi, fields: [
	//																						new (Token.Source,  FieldType.StringAnsi, length: 32),
	//																						new (Token.Value,   FieldType.StringAnsi, length: 128),
	//																					]);

	//public static readonly Field[] Software = [
	//												new (Token.Metadata,
	//												[
	//													new (Token.Version, FieldType.StringUtf8, length: 16)
	//												]),
	//												new (Token.URI,         FieldType.URI, length: 1024),
	//												new (Token.Tags,        FieldType.StringUtf8, FieldFlag.Optional, length: 128),
	//												new (Token.UILanguages, flags : FieldFlag.Optional, fields:
	//												[
	//													new (Token.Language, flags: FieldFlag.Multi, type: FieldType.LanguageCode),
	//												]),
	//												new (Token.DescriptionMinimal, flags: FieldFlag.Multi, fields:
	//												[
	//													new (Token.Language,FieldType.LanguageCode, length: 8),
	//													new (Token.Value,   FieldType.TextUtf8, length: 1024),
	//												]),
	//												new (Token.DescriptionMaximal, flags: FieldFlag.Multi, fields:
	//												[
	//													new (Token.Language,    FieldType.LanguageCode, length: 8),
	//													new (Token.Value,       FieldType.TextUtf8, length: int.MaxValue),
	//												]),
	//												new (Token.Logo,                FieldType.FileId),
	//												///new (Token.Logo16x16,			FieldType.FileId),
	//												new (Token.LicenseType,         FieldType.StringUtf8, length: 256),
	//												new (Token.LicensingDetailsUrl, FieldType.URL, FieldFlag.Optional, length: 256), /// a link to publisher website where various licensing details are described
	//												new (Token.EULA,                FieldType.TextUtf8, length: 65536), /// full text of EULA
	//												new (Token.Price,               FieldType.Money, FieldFlag.Optional), /// if  a price is fixed
	//												new (Token.Art,
	//												[
	//													new (Token.Screenshot, flags: FieldFlag.Multi, fields:
	//													[
	//														new (Token.Id, FieldType.FileId),
	//													]),
	//													new (Token.Video, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
	//													[
	//														new (Token.URI, FieldType.URI),
	//													]),
	//												]),
	//												new (Token.Release, FieldType.StringUtf8, length: 16, flags: FieldFlag.Multi, fields: /// Any name that describes platform and functionality specifics
	//												[
	//													new (Token.Version, FieldType.StringUtf8, length: 16),
	//													new (Token.Date,    FieldType.Date),

	//													new (Token.Distributive, flags: FieldFlag.Multi, fields:		/// a form of distribution
	//													[
	//														new (Token.Type,    FieldType.DistributionType),			/// archive, exe/msi installer, torrent, rdn package etc.
	//														new (Token.Source,  FieldType.URI,  flags: FieldFlag.Multi)	/// links
	//													]),

	//													new (Token.Requirements,
	//													[
	//														new (Token.Platform,
	//														[
	//															new (Token.Minimal,
	//															[
	//																new (Token.Hardware, flags: FieldFlag.Optional, fields:
	//																[
	//																	new (Token.CPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.GPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.NPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.RAM,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.HDD,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																]),
	//																new (Token.Software, flags: FieldFlag.Optional, fields:
	//																[
	//																	new (Token.OS,              FieldType.StringAnsi),
	//																	new (Token.Architecture,    FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.Version,         FieldType.StringAnsi,       FieldFlag.Optional),
	//																])
	//															]),
	//															new (Token.Recommended, flags: FieldFlag.Optional, fields:
	//															[
	//																new (Token.Hardware, flags: FieldFlag.Optional, fields:
	//																[
	//																	new (Token.CPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.GPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.NPU,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.RAM,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.HDD,             FieldType.StringAnsi,       FieldFlag.Optional),
	//																]),
	//																new (Token.Software, flags: FieldFlag.Optional, fields:
	//																[
	//																	new (Token.OS,              FieldType.StringAnsi),
	//																	new (Token.Architecture,    FieldType.StringAnsi,       FieldFlag.Optional),
	//																	new (Token.Version,         FieldType.StringAnsi,       FieldFlag.Optional),
	//																])
	//															])
	//														]),
	//													]),
	//												])
	//											];
}