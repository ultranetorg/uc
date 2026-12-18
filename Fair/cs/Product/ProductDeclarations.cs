namespace Uccs.Fair;

public partial class Product
{
	public static Field[] FindDeclaration(ProductType type) =>	type switch
																{
																	ProductType.Book => Book,
																	ProductType.Game => Game,
																	ProductType.Movie => Video,
																	ProductType.Software => Software,
																	ProductType.Music => Music,
																	_ => throw new IntegrityException()
																};

	public static FieldValue[] ParseDefinition(Field[] definition, string text)
	{
		var x = new Xon(text);

		FieldValue[] parse(Field parent, List<Xon> nodes)
		{
			var a = new List<FieldValue>();

			foreach(var i in nodes)
			{
				var t = Enum.Parse<Token>(i.Name);
				var d = (parent == null ? definition.FirstOrDefault(j => j.Name == t) : parent.FindChild(t)) ?? throw new ArgumentException($"Unknown field {i.Name}");

				a.Add(new FieldValue(t, d.Type != FieldType.None ? FieldValue.Parse(d.Type, i.Get<string>()) : null, parse(d, i.Nodes)));
			}

			return a.ToArray();
		}

		return parse(null, x.Nodes);
	}

	static Field Country(Token token = Token.Country) => new(token, FieldType.StringAnsi, FieldFlag.Multi, length: 4); /// ISO 3166-1 alpha-2, ISO 3166-3 for former countries (SUHH)

	static Field Credit(FieldFlag flags) =>
		new(Token.Credit, flags: flags, fields:
		[
			new (Token.Type,	FieldType.StringAnsi,	length: 32),		/// Author, Compiler, Illustrator, Translator, Editor, Narrator
			new (Token.Name,	FieldType.StringUtf8,	length: 256),
			Uri(FieldFlag.Optional),
		]);

	static Field Localized(Token name, FieldFlag flags, FieldType type = FieldType.TextUtf8, long length = int.MaxValue)
		=> new(name, flags: flags, fields: [
												Language(),
												new(Token.Value, type, length: length)
											]);

	static Field Language(FieldFlag fieldFlag = FieldFlag.None, Token token = Token.Language) => new(token, FieldType.LanguageCode, fieldFlag, length: 8);

	static Field Uri(FieldFlag flag = FieldFlag.None) => new(Token.URI, FieldType.URI, flag, length: 1024);

	/// a company, a team or a person
	static Field Party(Token token, FieldFlag flags = FieldFlag.None) =>
		new(token, flags: flags, fields:
		[
			new (Token.Name, FieldType.StringUtf8, length: 256),
			Uri(FieldFlag.Optional),
		]);

	static Field[] Common(bool includeEula = false) =>	[
															new (Token.Metadata,
															[
																new (Token.Version, FieldType.StringUtf8, length: 16)
															]),
															Uri(),
															Localized(Token.DescriptionMinimal, FieldFlag.Multi, length: 1024),
															Localized(Token.DescriptionMaximal, flags: FieldFlag.Multi),
															new (Token.LicenseType,			FieldType.StringUtf8, length: 256),
															new (Token.LicensingDetailsUrl,	FieldType.URL, FieldFlag.Optional, length: 256), /// a link to publisher website where various licensing details are described
															..(includeEula ? new Field[] { new (Token.EULA, FieldType.TextUtf8, length: 65536) } : []), /// full text of EULA
															new (Token.Price,				FieldType.Money, FieldFlag.Optional), /// if a price is fixed
														];

	/// an age rating differs from country to country
	static readonly Field AgeRatings =	new(Token.AgeRating, flags: FieldFlag.Optional | FieldFlag.Multi, fields:	[
																														new (Token.Authority,	FieldType.StringAnsi,	length: 16),
																														new (Token.Value,		FieldType.StringAnsi,	length: 16),
																													]);

	static readonly Field Art = new(Token.Art, flags: FieldFlag.Optional, fields:	[
													new (Token.Image, flags: FieldFlag.Optional, fields:
													[
														new (Token.Id, FieldType.FileId, FieldFlag.Multi),
													]),
													new (Token.Video, flags: FieldFlag.Optional, fields: /// trailers, gameplay
													[
														Uri(FieldFlag.Multi),
													]),
												]);

	static readonly Field ContentType =		new(Token.Type, FieldType.StringAnsi, length: 32);

	static readonly Field Distributive =	new(Token.Distributive, FieldType.StringUtf8, flags: FieldFlag.Multi | FieldFlag.Tree | FieldFlag.Optional, fields:     /// a form of distribution
											[
												new (Token.Type,	FieldType.DistributionType),		/// archive, exe/msi installer, torrent, rdn package etc.
												new (Token.Source,	FieldType.URI,				FieldFlag.Optional),	/// links
											]);

	static readonly Field Genre = new(Token.Genre, flags: FieldFlag.Optional, fields:	[
																							new(Token.Value, FieldType.StringAnsi, FieldFlag.Multi, 32), // List of genres: Horror, RTS etc
																						]);

	static readonly Field SoftwareRelease = new(Token.Release, FieldType.StringUtf8, length: 128, flags: FieldFlag.Multi, /// Windows | Linux | macOS | HarmonyOS - human readable string
		fields:	[
					new (Token.Date,	FieldType.Date, FieldFlag.Optional),
					new (Token.Version,	FieldType.StringUtf8, length: 16),

					Distributive,

					new (Token.Requirements, flags: FieldFlag.Optional, fields:
					[
						new (Token.Software, flags: FieldFlag.Optional, fields: // Can be windows or direct x or dotnet runtime.
						[
							new (Token.Name, FieldType.StringAnsi,  FieldFlag.Multi),
						]),
						new (Token.Hardware, flags: FieldFlag.Optional, fields:
						[
							new (Token.Minimal, flags: FieldFlag.Optional, fields:
							[
								new (Token.CPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.GPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.NPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.RAM,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.HDD,		FieldType.StringAnsi,	FieldFlag.Optional),
							]),
							new (Token.Recommended, flags: FieldFlag.Optional, fields:
							[
								new (Token.CPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.GPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.NPU,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.RAM,		FieldType.StringAnsi,	FieldFlag.Optional),
								new (Token.HDD,		FieldType.StringAnsi,	FieldFlag.Optional),
							]),
						]),
					]),
				]);

	static readonly Field[] Book =		[
											..Common(),
											Language(token: Token.OriginalLanguage, fieldFlag: FieldFlag.Optional),		// Optional, если книга содержит только картинки (?)
											new (Token.OfficialReleaseYear, FieldType.Integer),							// год первой публикации, < 0 — до н. э.
											Genre,
											AgeRatings,
											Credit(FieldFlag.Optional | FieldFlag.Multi),								// авторы, составители
											new (Token.OriginalCover, FieldType.FileId, FieldFlag.Optional),

											// нет Series — отдельная книга
											new (Token.Series, FieldType.StringUtf8, length: 128, flags: FieldFlag.Optional, fields:		// "Сказки народов мира"
											[
												new (Token.Total,	FieldType.Integer, FieldFlag.Optional),									// томов в серии: 10
												new (Token.Number,	FieldType.Integer, FieldFlag.Optional | FieldFlag.ThisOrAnother),		// продукт — отдельный том: его номер
												new (Token.Book,	flags: FieldFlag.Optional | FieldFlag.Multi | FieldFlag.ThisOrAnother, fields:					// продукт — вся серия: её тома
												[
													new (Token.Number,			FieldType.Integer),
													new (Token.OriginalTitle,	FieldType.StringUtf8,	FieldFlag.Optional, length: 256),	// "Сказки русских писателей XX века"
													new (Token.Cover,			FieldType.FileId,		FieldFlag.Optional),
													Localized(Token.Title, FieldFlag.Optional | FieldFlag.Multi, FieldType.StringUtf8, 256),
													Localized(Token.DescriptionMaximal, FieldFlag.Optional | FieldFlag.Multi),
													Credit(FieldFlag.Optional | FieldFlag.Multi),
												]),
											]),

											new (Token.Release, FieldType.StringUtf8, flags: FieldFlag.Multi, length: 128, fields:			// "Эксмо, 2015, твёрдый переплёт"
											[
												new (Token.Number,	FieldType.Integer,		FieldFlag.Optional),							// том серии; нет — комплект или отдельная книга
												new (Token.Date,	FieldType.Date),
												new (Token.ISBN,	FieldType.StringAnsi,	FieldFlag.Optional,	length: 17),				// бывает и у аудиокниг
												Language(),
												Credit(FieldFlag.Optional | FieldFlag.Multi),												// переводчик, редактор, иллюстратор, чтец
												Party(Token.Publisher,  FieldFlag.Optional | FieldFlag.Multi),
												new (Token.Cover, FieldType.FileId, FieldFlag.Optional),

												new (Token.Print, flags: FieldFlag.Optional | FieldFlag.ThisOrAnother, fields:
												[
													new (Token.Pages,	FieldType.Integer,		FieldFlag.Optional),
													new (Token.Format,	FieldType.StringAnsi,	FieldFlag.Optional, length: 32),			// Hardcover, Paperback
												]),
												new (Token.Audio, flags: FieldFlag.Optional | FieldFlag.ThisOrAnother, fields:
												[
													new (Token.Duration,	FieldType.Integer),												// секунды
													new (Token.Type,		FieldType.StringAnsi,	FieldFlag.Optional,		length: 16),	// Unabridged, Abridged, Dramatized
													new (Token.Format,		FieldType.StringAnsi,	FieldFlag.Optional,		length: 32),	// MP3 128 kbps, M4B, FLAC
												]),

												Distributive,
											]),
										];

		static readonly Field[] Video =	[
											..Common(),
											new (Token.OfficialReleaseDate, FieldType.Date),
											Party(Token.Studio, FieldFlag.Optional|FieldFlag.Multi),
											ContentType,																	// Movie, Series, Miniseries, Short, Concert, Lecture, Clip
											Language(token: Token.OriginalLanguage, fieldFlag: FieldFlag.Optional),			/// zxx for a silent film, empty for music video without voice.
											new(Token.Country, flags: FieldFlag.Optional, fields:	[
																										Country(Token.Value)
																									]),
											Art,
											Genre,
											AgeRatings,
											new (Token.Duration,		FieldType.Integer,		FieldFlag.Optional),	/// seconds
											new (Token.OriginalPoster,	FieldType.FileId),
											new (Token.Poster, flags: FieldFlag.Optional|FieldFlag.Multi, fields:	[
																														Country(), /// the language of the lettering
																														new (Token.Id, FieldType.FileId),
																													]),

											new (Token.Episode, flags: FieldFlag.Optional|FieldFlag.Multi, fields:
											[
												new (Token.Season,					FieldType.Integer, FieldFlag.Optional),		// may be absent if there is only one season
												new (Token.Number,					FieldType.Integer, FieldFlag.Optional),		// May be absent if not a series
												new (Token.Date,					FieldType.Date),							// Release date
												new (Token.OriginalTitle,			FieldType.StringUtf8, FieldFlag.Optional,						length: 256),
												Localized(Token.Title,				FieldFlag.Optional | FieldFlag.Multi,	FieldType.StringUtf8,	256),
												Localized(Token.DescriptionMaximal,	FieldFlag.Optional|FieldFlag.Multi),
												new (Token.Still,					FieldType.FileId,   FieldFlag.Optional),
												new (Token.Duration,				FieldType.Integer),							// Duration in seconds

												//Localized(Token.DescriptionMinimal, FieldFlag.Optional|FieldFlag.Multi, 1024),
												Credit(FieldFlag.Optional|FieldFlag.Multi), /// if differs from the crew of the series
											]),

											new (Token.Release, FieldType.StringUtf8, length: 128, flags: FieldFlag.Multi, fields: /// LostFilm, WEB-DL 1080p, Дубляж (Audio + Video quality)
											[
												/// Season + Number - an episode; Season - a whole season; neither - a movie or a whole series. For a single-season series Number alone means an episode
												new (Token.Season,			FieldType.Integer,		FieldFlag.Optional),
												new (Token.Number,			FieldType.Integer,		FieldFlag.Optional),
												new (Token.Date,			FieldType.Date),
												new (Token.Video,
												[
													new(Token.Resolution,	FieldType.StringAnsi,						length: 16),	/// 1920x1080, 2160p
													new(Token.Codec,		FieldType.StringAnsi,						length: 16),	/// H.264, HEVC, AV1

													//new (Token.HDR,		FieldType.StringAnsi, FieldFlag.Optional, length: 32),		/// HDR10, Dolby Vision
												]),
												new (Token.Audio, flags: FieldFlag.Multi | FieldFlag.Optional, fields:					// Optional for silent film
												[
													new (Token.Type,		FieldType.StringAnsi,						length: 16),	/// Original, Dub, Voiceover, Commentary
													Language(),
													new (Token.Author,		FieldType.StringUtf8,	FieldFlag.Optional,	length: 256),	/// a dubbing or voiceover studio, a translator
													new (Token.Format,		FieldType.StringAnsi,						length: 32),	/// AAC 2.0, AC3 5.1, DTS-HD MA 7.1
												]),
												new (Token.Subtitle, flags: FieldFlag.Multi | FieldFlag.Optional, fields:
												[
													new (Token.Type,		FieldType.StringAnsi,	FieldFlag.Optional,	length: 16),	/// Full, Forced, SDH
													Language(),
													new (Token.Author,		FieldType.StringUtf8,	FieldFlag.Optional,	length: 256),
												]),

												Distributive
											]),

											Credit(FieldFlag.Optional|FieldFlag.Multi),
											//Franchise()
										];

	/// a music track; Number is the position on the album (on the disc)
	static Field Track(FieldFlag flags) =>
		new(Token.Track, FieldType.StringUtf8, flags, length: 512, fields:								// "Hold On"
		[
			new (Token.Disc,		FieldType.Integer,		FieldFlag.Optional),						// номер диска
			new (Token.Number,		FieldType.Integer),													// номер трека
			new (Token.Duration,	FieldType.Integer),													// секунды
			new (Token.ISRC,		FieldType.StringAnsi,	FieldFlag.Optional,	length: 12),			// международный код записи
			new (Token.Preview,		FieldType.FileId,		FieldFlag.Optional),						// фрагмент для прослушивания, около 30 секунд
			Credit(FieldFlag.Optional | FieldFlag.Multi),												// feat., композитор, автор текста — если отличаются от альбома
		]);

	/// Один альбом — один Album с треками. Песня с альбома — один Album с одним Track и Total.
	/// Несколько альбомов — несколько Album с Number, на который ссылается Release.Number
	static readonly Field[] Music =		[
											..Common(),
											new (Token.OfficialReleaseDate, FieldType.Date),											// первый выход: альбома, песни или первого альбома набора
											ContentType,																				// Album, EP, Single, Track (песня с альбома), Collection (несколько альбомов), Compilation, Soundtrack, Live
											Credit(FieldFlag.Optional | FieldFlag.Multi),												// Исполнитель(обязательно), композитор, продюсер, дирижёр, оркестр
											Genre,
											AgeRatings,
											Language(token: Token.OriginalLanguage, fieldFlag: FieldFlag.Optional),						// Optional, если только музыка
											new (Token.OriginalCover, FieldType.FileId, FieldFlag.Optional),
											Art,																						// Сканы буклета, фотографии + Видеоклипы

											new (Token.Album, FieldType.StringUtf8, length: 128, flags: FieldFlag.Multi, fields:		// "Rubber Bullets"
											[
												new (Token.Number,	FieldType.Integer,		FieldFlag.Optional),						// порядковый номер альбома в продукте; нужен, если альбомов несколько
												new (Token.Type,	FieldType.StringAnsi,	FieldFlag.Optional,	length: 16),			// Album, EP, Single, Live
												new (Token.Date,	FieldType.Date,			FieldFlag.Optional),						// выход альбома
												new (Token.Total,	FieldType.Integer,		FieldFlag.Optional),						// треков на альбоме, если описаны не все: 5-й трек из 12
												new (Token.Cover,	FieldType.FileId,		FieldFlag.Optional),
												Credit(FieldFlag.Optional | FieldFlag.Multi),											// если отличаются от указанных у продукта
												Track(FieldFlag.Multi),
											]),

											new (Token.Release, FieldType.StringUtf8, length: 128, flags: FieldFlag.Multi, fields:		// "Rubber Bullets 2026 Remaster, FLAC 24/96"
											[
												new (Token.Number,			FieldType.Integer,		FieldFlag.Optional),				// Album.Number; нет — весь продукт: единственный альбом, песня или бокс-сет
												new (Token.Date,			FieldType.Date),											// дата выхода этого издания
												Party(Token.Label,			FieldFlag.Optional | FieldFlag.Multi),
												new (Token.CatalogNumber,	FieldType.StringAnsi,	FieldFlag.Optional,	length: 32),	// каталожный номер у лейбла
												new (Token.Barcode,			FieldType.StringAnsi,	FieldFlag.Optional,	length: 14),	// UPC или EAN
												new (Token.Format,			FieldType.StringAnsi,	FieldFlag.Optional,	length: 32),	// FLAC 24/96, MP3 320 kbps
												new (Token.Cover,			FieldType.FileId,		FieldFlag.Optional),
												Track(FieldFlag.Optional | FieldFlag.Multi),											// бонус-треки этого издания (deluxe)

												Distributive,
											]),
										];

	static readonly Field[] Software =	[
											..Common(includeEula: true),
											new (Token.OfficialReleaseDate, FieldType.Date),
											new (Token.Logo, FieldType.FileId),
											new (Token.UILanguages,	flags : FieldFlag.Optional, fields:
											[
												new (Token.Language, flags: FieldFlag.Multi, type: FieldType.LanguageCode),
											]),
											Party(Token.Developer, FieldFlag.Multi | FieldFlag.Optional),
											Art,
											SoftwareRelease,

											//new (Token.Slogan, FieldType.StringUtf8, FieldFlag.Optional, length: 128)
											//new (Token.Tags, FieldType.StringUtf8, FieldFlag.Optional, length: 128),
											//new (Token.Logo16x16, FieldType.FileId),
										];

	static readonly Field[] Game =		[
											..Common(includeEula: true),
											new (Token.OfficialReleaseDate, FieldType.Date), // 1999 for StarCraft
											new (Token.Logo,	FieldType.FileId),
											new (Token.Cover,	FieldType.FileId, FieldFlag.Optional),
											Genre,
											new (Token.Mode,	[
																	new (Token.Value, FieldType.StringAnsi, FieldFlag.Multi, 32), // List of modes: Singleplayer, Multiplayer, Co-op, Split-screen, MMO
																]),
											new (Token.Input,	[
																	new (Token.Value, FieldType.StringAnsi, FieldFlag.Multi, 32), // List of input methods: Keyboard+Mouse, Gamepad, Touch, VR
																]),
											new (Token.Localization, flags: FieldFlag.Optional, fields:
											[
												new (Token.Interface,	FieldType.LanguageCode,	FieldFlag.Multi,					length: 8),
												new (Token.Audio,		FieldType.LanguageCode,	FieldFlag.Optional|FieldFlag.Multi,	length: 8),
												new (Token.Subtitle,	FieldType.LanguageCode,	FieldFlag.Optional|FieldFlag.Multi,	length: 8),
											]),
											AgeRatings,
											Party(Token.Developer, FieldFlag.Multi | FieldFlag.Optional),
											Art,
											SoftwareRelease,

											//new (Token.Players,      FieldType.Integer, FieldFlag.Optional), /// the maximum number of players if game not singleplayer
										];
}
