namespace Uccs.Net;

public class NetXonTextValueSerializator : XonTextValueSerializator
{
	public new static readonly XonTextValueSerializator Default = new NetXonTextValueSerializator();

	public override object Set(Xon node, object val)
	{
		if(val == null)
			return null;

		if(val is Secp256k1Key k)
			return k.Secret.ToHex();

		if(	val is PublicKey ||
			val is Time ||
			val is Endpoint ||
			val is AutoId ||
			val is Unit)
			return val.ToString();

		return base.Set(node, val);
	}

	public override object Get(Xon node, object value, Type type)
	{
		var v = value as string;

		if(type == typeof(Secp256k1Key))			return new Secp256k1Key(v.FromHex());
		if(type == typeof(PublicKey))		return PublicKey.Parse(v);
		if(type == typeof(Time))				return Time.Parse(v);
		if(type == typeof(Unit))				return Unit.Parse(v);
		if(type == typeof(AutoId))				return AutoId.Parse(v);
		if(type == typeof(Endpoint))			return Endpoint.Parse(v);

		return base.Get(node, value, type);
	}
}
