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

	static readonly Field[] Book = [
										new (Token.DescriptionMinimal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value, FieldType.TextUtf8, length: 1024),
																		]),
										new (Token.DescriptionMaximal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value,   FieldType.TextUtf8, length: int.MaxValue),
																		]),
										new (Token.ISBN, FieldType.StringAnsi, length: 13),
									];

	static readonly Field[] Game = [
										new (Token.DescriptionMinimal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value, FieldType.TextUtf8, length: 1024),
																		]),
										new (Token.DescriptionMaximal,  [
																			new (Token.Language,FieldType.LanguageCode, length: 8),
																			new (Token.Value,   FieldType.TextUtf8, length: int.MaxValue),
																		]),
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
											new (Token.Metadata,
											[
												new (Token.Version, FieldType.StringUtf8, length: 16)
											]),
											new (Token.URI,         FieldType.URI, length: 1024),
											new (Token.Tags,        FieldType.StringUtf8, FieldFlag.Optional, length: 128),
											new (Token.UILanguages, flags : FieldFlag.Optional, fields:
											[
												new (Token.Language, flags: FieldFlag.Multi, type: FieldType.LanguageCode),
											]),
											new (Token.DescriptionMinimal, flags: FieldFlag.Multi, fields:
											[
												new (Token.Language,    FieldType.LanguageCode, length: 8),
												new (Token.Value,       FieldType.TextUtf8,     length: 1024),
											]),
											new (Token.DescriptionMaximal, flags: FieldFlag.Multi, fields:
											[
												new (Token.Language,    FieldType.LanguageCode, length: 8),
												new (Token.Value,       FieldType.TextUtf8, length: int.MaxValue),
											]),
											new (Token.Logo,                FieldType.FileId),
											new (Token.LicenseType,         FieldType.StringUtf8, length: 256),
											new (Token.LicensingDetailsUrl, FieldType.URL, FieldFlag.Optional, length: 256), /// a link to publisher website where various licensing details are described
											new (Token.EULA,                FieldType.TextUtf8, length: 65536), /// full text of EULA
											new (Token.Price,               FieldType.Money, FieldFlag.Optional), /// if  a price is fixed
											new (Token.Art,
											[
												new (Token.Screenshot, fields:
												[
													new (Token.Id, FieldType.FileId, FieldFlag.Multi),
												]),
												new (Token.Video, flags: FieldFlag.Optional, fields:
												[
													new (Token.URI, FieldType.URI, FieldFlag.Multi),
												]),
											]),
											new (Token.OfficialReleaseDate, FieldType.Date, FieldFlag.Optional), // 1999 for StarCraft

											new (Token.Release, FieldType.StringUtf8, length: 64, flags: FieldFlag.Multi, fields: /// Windows | Linux | macOS | HarmonyOS - human readable string
											[
												new (Token.Date,    FieldType.Date, FieldFlag.Optional), // 1999 for StarCraft
												new (Token.Version, FieldType.StringUtf8, length: 16),

												new (Token.Distributive, FieldType.StringUtf8, flags: FieldFlag.Multi | FieldFlag.Tree, fields:		/// a form of distribution
												[
													new (Token.Type,    FieldType.DistributionType),		/// archive, exe/msi installer, torrent, rdn package etc.
													new (Token.Source,  FieldType.URI, FieldFlag.Optional),	/// links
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
															new (Token.CPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.GPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.NPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.RAM,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.HDD,     FieldType.StringAnsi,   FieldFlag.Optional),
														]),
														new (Token.Recommended, flags: FieldFlag.Optional, fields:
														[
															new (Token.CPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.GPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.NPU,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.RAM,     FieldType.StringAnsi,   FieldFlag.Optional),
															new (Token.HDD,     FieldType.StringAnsi,   FieldFlag.Optional),
														]),
													]),
												]),
											]),
											///new (Token.Logo16x16,			FieldType.FileId),
										];
}
