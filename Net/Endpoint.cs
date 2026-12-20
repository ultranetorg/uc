using System.Net;

namespace Uccs.Net;

public class Endpoint : IBinarySerializable, IEquatable<Endpoint>
{
	public IPAddress	IP {get; set;}
	public ushort		Port {get; set;}

	public byte[]		Raw => [..IP.GetAddressBytes(), ..BitConverter.GetBytes(Port)];

	public static EqualityComparer<Endpoint>	IPAddressComparer  = EqualityComparer<Endpoint>.Create((i, j) => i.IP.Equals(j.IP), i => i.IP.GetHashCode());

	public static bool operator == (Endpoint a, Endpoint b) => a is null && b is null || a.Equals(b);
	public static bool operator != (Endpoint a, Endpoint b) => !(a == b);

	public Endpoint()
	{
	}

	public Endpoint(IPAddress ip, ushort port)
	{
		IP = ip;
		Port = port;
	}

	public override string ToString()
	{
		return $"{IP}:{Port}";
	}

	public void Read(Reader reader)
	{
		IP = reader.ReadIPAddress();
		Port = reader.ReadUInt16();
	}

	public void Write(Writer writer)
	{
		writer.Write(IP);
		writer.Write(Port);
	}

	public override bool Equals(object o)
	{
		return o is Endpoint e && Equals(e);
	}

	public override int GetHashCode()
	{
		return HashCode.Combine(IP, Port);
	}

	public bool Equals(Endpoint e)
	{
		return  e != null && IP.Equals(e.IP) && Port == e.Port;
	}

	public static Endpoint Parse(string v)
	{
		var i = v.IndexOf(':');

		return new Endpoint(IPAddress.Parse(v.AsSpan(0, i)), ushort.Parse(v.AsSpan(i + 1)));
	}
}
