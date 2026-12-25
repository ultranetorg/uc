namespace Uccs.Net;

public class Genesis : Operation
{
	public override string		Explanation => null;
	
	public Genesis()
	{
	}
	
	public override bool IsValid(McvNet net)
	{ 
		return true;
	}
	
	protected virtual void Declare(Execution execution, Member generator)
	{
	}

	public override void Read(Reader reader)
	{
	}

	public override void Write(Writer writer)
	{
	}

	public override void Execute(Execution execution)
	{
		if(execution.Round.Id != 0)
		{
			Error = NotAvailable;
			return;
		}

		var a = execution.CreateUser(execution.Net.Father0Name);

		a.Key		= execution.Net.Father0Key;
		execution.AffectBalance(a, Asset.Spacetime, execution.Net.InitialSpacetimeSupply - execution.Net.ReservedSpacetimeSupply, ref Error);

		var	c = execution.AffectCandidate(a.Id);

		c.Generator			= a.Id;
		c.Beneficiary		= a.Id;
		c.GraphEndpoints	= [execution.Net.Father0EP];

		Declare(execution, c);
	}
}
