using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Uccs.Net;

public struct Time : IBinarySerializable
{
	public long						Seconds;
	public long						Hours => Seconds/TimeSpan.SecondsPerHour;
	public long						Days => Seconds/TimeSpan.SecondsPerDay;
	public long						Months => Seconds/(TimeSpan.SecondsPerDay * 30);
	public long						Years => Seconds/(TimeSpan.SecondsPerDay * 365);
	public const string				DateFormat = "yyyy-MM-dd HH:mm:ss";

	public static readonly Time		Zero = new Time(0);
	public static readonly Time		Empty = new Time(-1);
	public static DateTime			Start = new DateTime(FirstYear, 1, 1, 0, 0, 0, DateTimeKind.Utc);
	public const short				FirstYear = 2026;

	public static Time				operator -  (Time a, Time b) => new Time(a.Seconds - b.Seconds);
	public static Time				operator +  (Time a, Time b) => new Time(a.Seconds + b.Seconds);
	public static bool				operator <  (Time a, Time b) => a.Seconds < b.Seconds;
	public static bool				operator >  (Time a, Time b) => a.Seconds > b.Seconds;
	public static bool				operator <= (Time a, Time b) => a.Seconds <= b.Seconds;
	public static bool				operator >= (Time a, Time b) => a.Seconds >= b.Seconds;
	public static bool				operator == (Time a, Time b) => a.Seconds == b.Seconds;
	public static bool				operator != (Time a, Time b) => a.Seconds != b.Seconds;

	public static Time				Now(IClock clock) => new Time(clock.Now - Start);
	public string					ToString(string format) => (Start + TimeSpan.FromSeconds(Seconds)).ToString(format);
	public TimeSpan					ToTimeSpan() => TimeSpan.FromSeconds(Seconds);
	public static Time				Max(Time a, Time b) => a > b ? a : b;

	public int DaysInt
	{
		get
		{
			var d = Seconds/TimeSpan.SecondsPerDay;

			if(d < int.MinValue || d > int.MaxValue)
				throw new OverflowException();

			return (int)d;
		}
	}

	public Time()
	{
	}

	public Time(long seconds)
	{
		Seconds = seconds;
	}
	
	public Time(TimeSpan time)
	{
		Seconds = (int)(time.Ticks/TimeSpan.TicksPerSecond);
	}

	public override string ToString()
	{
		return ToString(DateFormat);
	}

	public static Time Parse(string v)
	{
		return new Time(DateTime.ParseExact(v, DateFormat, CultureInfo.InvariantCulture) - Start);
	}

	public override bool Equals(object o)
	{
		return o != null && o is Time t && t.Seconds == Seconds;
	}

	public override int GetHashCode()
	{
		return Seconds.GetHashCode();
	}

	public static Time FromHours(int hours)
	{
		return new Time(hours * TimeSpan.SecondsPerHour);
	}

	public static Time FromYears(int years)
	{
		return FromDays(years * 365);
	}

	public static Time FromDays(int days)
	{
		return new Time(days * TimeSpan.SecondsPerDay);
	}

	public void Read(Reader r)
	{
		Seconds = r.Read7BitEncodedInt64();
	}

	public void Write(Writer w)
	{
		w.Write7BitEncodedInt64(Seconds);
	}
}

public class TimeJsonConverter : JsonConverter<Time>
{
	public override Time Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		return new Time(reader.GetInt32());
	}

	public override void Write(Utf8JsonWriter writer, Time value, JsonSerializerOptions options)
	{
		writer.WriteNumberValue(value.Seconds);
	}
}
