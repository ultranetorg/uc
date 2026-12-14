using System.Numerics;

namespace Uccs.Net;

public class HolderClassesIcca : IccpArgumentation
{
}

public class HolderClassesIccr : IccpResult
{
	public string[]			Classes { get; set; }

	public override void	Read(Reader reader) => Classes = reader.ReadArray(reader.ReadASCII);
	public override void	Write(Writer writer) => writer.Write(Classes, writer.WriteASCII);
}

public class HolderAssetsIcca : IccpArgumentation
{
	public byte[]	Entity { get; set; }

	public override void Read(Reader reader)
	{
		Entity = reader.ReadBytes();
	}

	public override void Write(Writer writer)
	{
		writer.WriteBytes(Entity);
	}
}

public class HolderAssetsIccr : IccpResult
{
	public Asset[]	Assets { get; set; }

	public override void Read(Reader reader) => Assets = reader.ReadArray<Asset>();
	public override void Write(Writer writer) => writer.Write(Assets);
}

public class AssetBalanceIcca : IccpArgumentation
{
	public byte[]	Entity { get; set; }
	public byte[]	Asset { get; set; }

	public override void Read(Reader reader)
	{
		Entity	= reader.ReadBytes();
		Asset	= reader.ReadBytes();
	}

	public override void Write(Writer writer)
	{
		writer.WriteBytes(Entity);
		writer.WriteBytes(Asset);
	}
}

public class AssetBalanceIccr : IccpResult
{
	public BigInteger		Balance {get; set;}

	public override void	Read(Reader reader) => Balance = reader.ReadBigInteger();
	public override void	Write(Writer writer) => writer.Write(Balance);
}

public class TransactIcca : IccpArgumentation
{
	public IccpTransaction[]	Transactions { get; set; }

	public override void Read(Reader reader)
	{
		Transactions = reader.ReadArrayVirtual<IccpTransaction>();
	}

	public override void Write(Writer writer)
	{
		writer.WriteVirtual(Transactions);
	}
}

public class TransactIccr : IccpResult
{
	public byte[]			TransactionId { get; set; }

	public override void	Read(Reader reader) => TransactionId = reader.ReadBytes();
	public override void	Write(Writer writer) => writer.WriteBytes(TransactionId);
}

