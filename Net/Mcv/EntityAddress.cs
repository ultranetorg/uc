using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uccs.Net;

public class EntityAddress : IBinarySerializable
{
	public byte				Table { get; set; }
	public EntityId			Id { get; set; }

	public bool				IsValid(McvNet net) => Table < net.Tables.Count;
	
	public EntityAddress(byte table, EntityId id)
	{
		Table = table;
		Id = id;
	}

	public EntityAddress()
	{
	}

	public override string ToString()
	{
		return $"{Table}/{Id}";
	}

	public static string Format<T>(T table, AutoId id) where T : unmanaged, Enum
	{
		return $"{table}/{id}";
	}

	public static string Format(McvNet net, byte table, EntityId id)
	{
		var t = net.Tables.First(j => j.Value.Id == table);

		return $"{t.Key}/{id}";
	}

	public static EntityAddress Parse(string text)
	{
		var i = text.IndexOf('/');

		if(i == -1 || i == 0 || i == text.Length-1)
			throw new FormatException($"{nameof(EntityAddress)} is not in valid format");

		return new EntityAddress(byte.Parse(text[..i]), AutoId.Parse(text.AsSpan(i + 1)));
	}

	public static EntityAddress Parse(McvNet net, string text)
	{
		var i = text.IndexOf('/');

		if(i == -1 || i == 0 || i == text.Length-1)
			throw new FormatException($"{nameof(EntityAddress)} is not in valid format");

		var t = net.Tables.First(j => j.Key.AsSpan().Equals(text.AsSpan(0, i), StringComparison.InvariantCultureIgnoreCase));

		return new EntityAddress(t.Value.Id, t.Value.IdType.GetMethod("Parse", [typeof(string)]).Invoke(null, [text.Substring(i + 1)]) as EntityId);
	}

// 	public static bool TryParse<T>(string text, out EntityAddress address) where T : unmanaged, Enum
// 	{
// 		address = null;
// 
// 		var i = text.IndexOf('/');
// 
// 		if(i == -1 || i == 0 || i == text.Length-1)
// 			return false;
// 
// 		if(!Enum.TryParse<T>(text.AsSpan(0, i), out var t))
// 			return false;
// 
// 		if(!AutoId.TryParse(text.Substring(i + 1), out var id))
// 			return false;
// 
// 		address = new EntityAddress((byte)(object)t, id);
// 
// 		return true;
// 	}

	public void Read(Reader reader)
	{
		Id		= reader.ReadVirtual<EntityId>();
		Table	= reader.ReadByte();
	}

	public void Write(Writer writer)
	{
		writer.WriteVirtual(Id);
		writer.Write(Table);
	}
}

public class EntityAddressJsonConverter : JsonConverter<EntityAddress>
{
	McvNet Net;

	public EntityAddressJsonConverter(McvNet net)
	{
		Net = net;
	}

	public override EntityAddress Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		return EntityAddress.Parse(Net, reader.GetString());
	}

	public override void Write(Utf8JsonWriter writer, EntityAddress value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(EntityAddress.Format(Net, value.Table, value.Id));
	}
}