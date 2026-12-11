namespace Uccs.Net;

public class MoneyEmission : Operation
{
	public AssetAmount		Amount { get; set; }

	public override string	Explanation => $"{nameof(Amount)}={Amount}";
	
	public MoneyEmission()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return Amount.IsValid();
	}

	public override void Read(Reader reader)
	{
		Amount = reader.Read<AssetAmount>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Amount);
	}

	public override void Execute(Execution execution)
	{
		if(!CanAccessAsset(execution, Amount.Name, out var a, ref Error))
			return;

		a = execution.Assets.Affect(a.Id);

		a.Balances = [Amount];
	}
}
