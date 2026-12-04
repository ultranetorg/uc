using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using NBitcoin.Secp256k1;

namespace Uccs.Net;

public enum SigningFeatures
{
	None = 0,
	Deterministic
}

public enum SignatureAlgorithm : byte
{
	None = 0,
	Secp256k1
}

public interface ISecretKey
{
	SignatureAlgorithm	SignatureAlgorithm => SignatureAlgorithm.Secp256k1;
	PublicKey			Public { get; }
	byte[]				Sign(byte[] hash, SigningFeatures features);
}

public class SecretKey : ISecretKey
{
	readonly ECPrivKey				Private;
	PublicKey						_Public;

	public byte[]					Secret { get; protected set; }
	public PublicKey				Public => _Public ??= new PublicKey(Private.CreateXOnlyPubKey().ToBytes(), Tag);
	public string					Tag { get; protected set; }
			
	readonly BIP340NonceFunction	Deterministic = new (new byte[32]);

	public virtual int				SignatureLength => 64;
	public static readonly byte[]	ZeroSignature = new byte[1 + 64];

	public SecretKey(byte[] secret, string tag = null)
	{
		Secret = secret;
		Private = ECPrivKey.Create(secret);
		Tag = tag;
	}

	public static SecretKey Create(string tag = null)
	{
		var k = new byte[32];
		RandomNumberGenerator.Fill(k);

		return new SecretKey(k){Tag = tag};
	}

	public byte[] Sign(byte[] hash, SigningFeatures features)
	{
		SecpSchnorrSignature s;

		while(!Private.TrySignBIP340(hash, features.HasFlag(SigningFeatures.Deterministic) ? Deterministic  : null, out s))
			;

		return s.ToBytes();
	}

	public static bool Verify(PublicKey publickey,  byte[] signature, byte[] hash)
	{
		if(!SecpSchnorrSignature.TryCreate(signature, out var s))
			return false;

		return ECXOnlyPubKey.Create(publickey.Bytes).SigVerifyBIP340(s, hash);
	}

	public override string ToString()
	{
		return Tag != null ? $"{Tag}/{Secret.ToHex()}" : Secret.ToHex();
	}

	public static SecretKey Parse(string text)
	{
		var i = text.IndexOf('/');

		if(i == 0)
		{
			return new SecretKey(text.FromHex());
		} 
		else
		{
			return new SecretKey(text.AsSpan(i + 1).FromHex(), text.Substring(0, i));
		}
	}
}

public class SecretKeyJsonConverter : JsonConverter<SecretKey>
{
	public override SecretKey Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
	{
		return new SecretKey(reader.GetString().FromHex());
	}

	public override void Write(Utf8JsonWriter writer, SecretKey value, JsonSerializerOptions options)
	{
		writer.WriteStringValue(value.Secret.ToHex());
	}
}
