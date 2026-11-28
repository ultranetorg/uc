using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;

namespace Uccs.Net;

public abstract class Api
{
	public const string						Nexus = "nexus/v0";
	public const string						Vault = "vault/v0";

	public static string					ForSystem(Zone zone, IPAddress ip, string path, bool ssl = false) => $"http{(ssl ? "s" : "")}://{ip}:{Port.Map(zone, KnownProtocol.SystemApi)}/{path}";
	public static string					ForNode(Net net, IPAddress ip, bool ssl = false) => $"http{(ssl ? "s" : "")}://{ip}:{net.ApiPort}";

	static HttpClient						_HttpClient;

	public static HttpClient HttpClient 
	{
		get
		{
			if(_HttpClient != null)
				return _HttpClient;

			var h = new HttpClientHandler();
			h.ServerCertificateCustomValidationCallback = (m, c, ch, e) => true;
			_HttpClient = new HttpClient(h);

			if(Debugger.IsAttached)
				_HttpClient.Timeout = Timeout.InfiniteTimeSpan;

			return _HttpClient;
		}
	}
}

public class NetJsonConfiguration : JsonConfiguration
{
	public NetJsonConfiguration()
	{
		Options = CreateOptions();
	}

	new public static JsonSerializerOptions CreateOptions()
	{
		var o = JsonConfiguration.CreateOptions();

		o.Converters.Add(new UnitJsonConverter());
		o.Converters.Add(new PublicKeyJsonConverter());
		o.Converters.Add(new SecretKeyJsonConverter());
		o.Converters.Add(new AutoIdJsonConverter());
		o.Converters.Add(new TimeJsonConverter());
		o.Converters.Add(new EntityAddressJsonConverter());

		o.TypeInfoResolver = new ApiTypeResolver();

		return o;
	}
}

public class ApiServerSettings : Settings
{
	public IPAddress		Local { get; set; }
	public IPAddress		Public { get; set; }
	public byte[]			AdminPasswordHash { get; set; }
	public bool				Ssl { get; set; }

	public ApiServerSettings() : base(XonTextValueSerializator.Default)
	{
	}

	public string PublicNodeAddress(Net net)
	{
		return Api.ForNode(net, Public, Ssl);
	}

	public string LocalNodeAddress(Net net)
	{
		return Api.ForNode(net, Local, false);
	}

	public string PublicSystemAddress(Zone zone, string path) 
	{
		return Api.ForSystem(zone, Public, path, Ssl);
	}

	public string LocalSystemAddress(Zone zone, string path)
	{
		return Api.ForSystem(zone, Local, path, false);
	}

	public ApiSettings ToSystemSettings(Zone zone, string path)
	{
		var s = new ApiSettings
				{
					AdminPasswordHash = AdminPasswordHash,
				};

		s.Addresses = [];
		
		if(Local != null)
			s.Addresses = [..s.Addresses, LocalSystemAddress(zone, path)];
		
		if(Public != null)
			s.Addresses = [..s.Addresses, PublicSystemAddress(zone, path)];

		s.Addresses = s.Addresses.Distinct().ToArray();

		return s;
	}

	public ApiSettings ToNodeSettings(Net net)
	{
		var s = new ApiSettings
				{
					AdminPasswordHash = AdminPasswordHash,
				};

		s.Addresses = [];
		
		if(Local != null)
			s.Addresses = [..s.Addresses, LocalNodeAddress(net)];
		
		if(Public != null)
			s.Addresses = [..s.Addresses, PublicNodeAddress(net)];

		s.Addresses = s.Addresses.Distinct().ToArray();

		return s;
	}
}


public class ApiTypeResolver : DefaultJsonTypeInfoResolver
{
	public ApiTypeResolver()
	{
		Modifiers.Add(	ti =>
					{
						if (ti.Type.IsSubclassOf(typeof(CodeException)))
						{
							foreach(var i in ti.Properties.Where(i => i.Name != nameof(CodeException.Code) && i.Name != nameof(CodeException.Details)))
							{
								i.ShouldSerialize = (p, v) => false;
							}
						}
					});
	}

	public override JsonTypeInfo GetTypeInfo(Type type, JsonSerializerOptions options)
    {
        var ti = base.GetTypeInfo(type, options);

        if(ti.Type == typeof(PeerRequest))
        {
            ti.PolymorphismOptions = new JsonPolymorphismOptions
									 {
										TypeDiscriminatorPropertyName = "$type",
										IgnoreUnrecognizedTypeDiscriminators = true,
										UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
									 };

			foreach(var i in typeof(Net).Assembly.DefinedTypes.Where(i => i.IsSubclassOf(ti.Type) && !i.IsAbstract && !i.IsGenericType).Select(i => new JsonDerivedType(i, i.Name.Substring(0, i.Name.Length - "Ppc".Length))))
			{
				ti.PolymorphismOptions.DerivedTypes.Add(i);
			}
        }

        if(ti.Type == typeof(Result))
        {
            ti.PolymorphismOptions = new JsonPolymorphismOptions
									 {
										TypeDiscriminatorPropertyName = "$type",
										IgnoreUnrecognizedTypeDiscriminators = true,
										UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
									 };

			foreach(var i in typeof(Net).Assembly.DefinedTypes.Where(i => i.IsSubclassOf(ti.Type) && !i.IsAbstract && !i.IsGenericType).Select(i => new JsonDerivedType(i, i.Name.Substring(0, i.Name.Length - "Ppr".Length))))
			{
				ti.PolymorphismOptions.DerivedTypes.Add(i);
			}
        }

        if(ti.Type == typeof(CodeException))
        {
            ti.PolymorphismOptions = new JsonPolymorphismOptions
									 {
										TypeDiscriminatorPropertyName = "$type",
										IgnoreUnrecognizedTypeDiscriminators = true,
										UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
									 };

			foreach(var i in typeof(Net).Assembly.DefinedTypes.Where(i => i.IsSubclassOf(ti.Type) && !i.IsAbstract && !i.IsGenericType).Select(i => new JsonDerivedType(i, i.Name.Substring(0, i.Name.Length - "Exception".Length))))
			{
				ti.PolymorphismOptions.DerivedTypes.Add(i);
			}
        }

        if(ti.Type == typeof(Operation))
        {
            ti.PolymorphismOptions = new JsonPolymorphismOptions
									 {
										TypeDiscriminatorPropertyName = "$type",
										IgnoreUnrecognizedTypeDiscriminators = true,
										UnknownDerivedTypeHandling = JsonUnknownDerivedTypeHandling.FailSerialization,
									 };

			foreach(var i in typeof(Net).Assembly.DefinedTypes.Where(i => i.IsSubclassOf(ti.Type) && !i.IsAbstract && !i.IsGenericType).Select(i => new JsonDerivedType(i, i.Name)))
			{
				ti.PolymorphismOptions.DerivedTypes.Add(i);
			}
        }

        return ti;
    }
}

public class JsonApiClient : JsonClient
{
	public JsonApiClient(string address, HttpClient http = null, int timeout = 30) : base(address, http ?? Api.HttpClient, timeout)
	{
		Options = NetJsonConfiguration.CreateOptions();
	}
}
