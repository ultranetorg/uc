namespace Uccs.Rdn;

public class AnalysisResultUpdation : RdnOperation
{
	public AutoId				Analysis { get; set; }
	public AnalysisResult		Result { get; set; }
	
	public override string		Explanation => $"Analysis={Analysis}, Result={Result}";
	public override bool		IsValid(McvNet net) => true;

	public AnalysisResultUpdation()
	{
	}
	
	public override void Write(Writer writer)
	{
		writer.Write(Analysis);
		writer.Write(Result);
	}
	
	public override void Read(Reader reader)
	{
		Analysis = reader.Read<AutoId>();
		Result	 = reader.Read<AnalysisResult>();
	}

	public override void Execute(RdnExecution execution)
	{
		if(!RequireResource(execution, Analysis, out var ad, out var ar))
			return;

		if(ar.Data == null)
		{
			Error = NoData;
			return;
		}

		var an = ar.Data.Get<Analysis>();

		var c = execution.Resources.Find(an.Consil)?.Data?.Get<Consil>();

		if(c == null)
		{
			Error = NotFound;
			return;
		}

		var aix = Array.IndexOf(c.Analyzers, User.Key);

		if(aix == -1)
		{
			Error = Denied;
			return;
		}

		ar = execution.Resources.Affect(Analysis);

		var r = an.Results.Find(i => i.Analyzer == aix);
		
 		if(r == null)
		{
			var o = execution.AffectUser(ad.Owner);

			an.Results.Add(new AnalyzerReport {Analyzer = (byte)aix, Result = Result});

			execution.AffectBalance(User, an.Reward.Name,  an.Reward.Amount/c.Analyzers.Length, ref Error);		if(Error != null) return;
			execution.AffectBalance(o,	  an.Reward.Name, -an.Reward.Amount/c.Analyzers.Length, ref Error);		if(Error != null) return;
		}
 		else
		{	
			r.Result = Result;
		}

		ar.Data = new ResourceData(ar.Data.Meaning, an);

		execution.DecreaseEnergyRating(User);
	}
}
