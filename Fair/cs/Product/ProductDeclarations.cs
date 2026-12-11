namespace Uccs.Fair;

public partial class Product
{
	public static Field[] FindDeclaration(ProductType type) =>	type switch
																{
																	ProductType.Book => Book,
																	ProductType.Game => Game,
																	ProductType.Movie => Movie,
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

	static Field Uri(FieldFlag flag = FieldFlag.None) => new(Token.URI, FieldType.URI, flag, length: 1024);

	static readonly Field[] Common =	[
											new (Token.Metadata,
											[
												new (Token.Version, FieldType.StringUtf8, length: 16)
											]),
											Uri(),
											new (Token.DescriptionMinimal, flags: FieldFlag.Multi, fields:
											[
												new (Token.Language,	FieldType.LanguageCode,	length: 8),
												new (Token.Value,		FieldType.TextUtf8,		length: 1024),
											]),
											new (Token.DescriptionMaximal, flags: FieldFlag.Multi, fields:
											[
												new (Token.Language,	FieldType.LanguageCode,	length: 8),
												new (Token.Value,		FieldType.TextUtf8,		length: int.MaxValue),
											]),
											new (Token.LicenseType,			FieldType.StringUtf8, length: 256),
											new (Token.LicensingDetailsUrl,	FieldType.URL, FieldFlag.Optional, length: 256), /// a link to publisher website where various licensing details are described
											new (Token.EULA,				FieldType.TextUtf8, length: 65536), /// full text of EULA
											new (Token.OfficialReleaseDate,	FieldType.Date), // 1999 for StarCraft
											new (Token.Price,				FieldType.Money, FieldFlag.Optional), /// if a price is fixed
										];

	/// an age rating differs from country to country
	static readonly Field AgeRatings =	new(Token.AgeRating, flags: FieldFlag.Optional | FieldFlag.Multi, fields:	[
																														new (Token.Authority,	FieldType.StringAnsi,	length: 16),
																														new (Token.Value,		FieldType.StringAnsi,	length: 16),
																													]);

	static readonly Field Art = new(Token.Art,	[
													new (Token.Screenshot, flags: FieldFlag.Optional, fields:
													[
														new (Token.Id, FieldType.FileId, FieldFlag.Multi),
													]),
													new (Token.Video, flags: FieldFlag.Optional, fields: /// trailers, gameplay
													[
														Uri(FieldFlag.Multi),
													]),
												]);

	static readonly Field SoftwareRelease = new(Token.Release, FieldType.StringUtf8, length: 64, flags: FieldFlag.Multi, /// Windows | Linux | macOS | HarmonyOS - human readable string
		fields:	[
					new (Token.Date,	FieldType.Date, FieldFlag.Optional),
					new (Token.Version,	FieldType.StringUtf8, length: 16),

					new (Token.Distributive, FieldType.StringUtf8, flags: FieldFlag.Multi | FieldFlag.Tree, fields:		/// a form of distribution
					[
						new (Token.Type,	FieldType.DistributionType),		/// archive, exe/msi installer, torrent, rdn package etc.
						new (Token.Source,	FieldType.URI, FieldFlag.Optional),	/// links
					]),

					new (Token.Requirements,
					[
						new (Token.Software, flags: FieldFlag.Optional, fields: // Can be windows or direct x or dotnet runtime.
						[
							new (Token.Name, FieldType.StringAnsi,  FieldFlag.Optional | FieldFlag.Multi),
						]),
						new (Token.Hardware,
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

	static readonly Field[] Book = [
										new (Token.DescriptionMinimal,  [
																			new (Token.Language,	FieldType.LanguageCode,	length: 8),
																			new (Token.Value,		FieldType.TextUtf8,		length: 1024),
																		]),
										new (Token.DescriptionMaximal,  [
																			new (Token.Language,	FieldType.LanguageCode,	length: 8),
																			new (Token.Value,		FieldType.TextUtf8,		length: int.MaxValue),
																		]),
										new (Token.ISBN, FieldType.StringAnsi, length: 13),
									];

	static readonly Field[] Movie = [
										new (Token.DescriptionMinimal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value, FieldType.TextUtf8, length: 1024),
																		]),
										new (Token.DescriptionMaximal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value,   FieldType.TextUtf8, length: int.MaxValue),
																		]),
									];

	static readonly Field[] Music = [
										new (Token.DescriptionMinimal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value, FieldType.TextUtf8, length: 1024),
																		]),
										new (Token.DescriptionMaximal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value,   FieldType.TextUtf8, length: int.MaxValue),
																		]),
									];

	static readonly Field[] Software = [
											..Common,
											new (Token.Logo, FieldType.FileId),
											new (Token.UILanguages,	flags : FieldFlag.Optional, fields:
											[
												new (Token.Language, flags: FieldFlag.Multi, type: FieldType.LanguageCode),
											]),
											Art,
											SoftwareRelease,

											//new (Token.Slogan, FieldType.StringUtf8, FieldFlag.Optional, length: 128)
											//new (Token.Tags, FieldType.StringUtf8, FieldFlag.Optional, length: 128),
											//new (Token.Logo16x16, FieldType.FileId),
										];

	static readonly Field[] Game = [
										..Common,
										new (Token.Logo,	FieldType.FileId),
										new (Token.Cover,	FieldType.FileId, FieldFlag.Optional),
										new (Token.Genre,	[ 
																new (Token.Value, FieldType.StringAnsi, FieldFlag.Multi, 32), // List of genres: Horror, RTS etc
															]),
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
										new(Token.Developer, flags: FieldFlag.Multi, fields:
										[
											new (Token.Name, FieldType.StringUtf8, length: 256),
											Uri(FieldFlag.Optional),
										]),
										Art,
										SoftwareRelease,

										//new (Token.Players,      FieldType.Integer, FieldFlag.Optional), /// the maximum number of players if game not singleplayer
									];
}
