using System.Numerics;

namespace Uccs.Rdn;

public class Consil : IBinarySerializable
{
	public long				PerByteFeeMinimum;
	public BigInteger		ResultFeeMinimum;
	public PublicKey[]		Analyzers;

	public const int		AnalyzersMaximum = 256;

	public void Read(Reader reader)
	{
		PerByteFeeMinimum	= reader.Read7BitEncodedInt64();
		ResultFeeMinimum		= reader.ReadBigInteger();
		Analyzers				= reader.ReadArray<PublicKey>();
	}

	public void Write(Writer writer)
	{
		writer.Write7BitEncodedInt64(PerByteFeeMinimum);
		writer.Write(ResultFeeMinimum);
		writer.Write(Analyzers);
	}

	public Consil Clone()
	{
		return	new Consil()	
				{
					PerByteFeeMinimum	= PerByteFeeMinimum, 
					ResultFeeMinimum		= ResultFeeMinimum, 
					Analyzers				= Analyzers
				};
	}
}

public enum AnalysisResult : byte
{
	None,
	Negative,
	Positive,
	Vulnerable,
}

public class AnalyzerReport
{
	public byte				Analyzer { get; set; }
	public AnalysisResult	Result { get; set; }

	public override string ToString()
	{
		return $"Analyzer={Analyzer}, Result={Result}";
	}
}

public class Analysis : IBinarySerializable
{
	public Urn						Release { get; set; }
	public AssetAmount				Reward { get; set; }
	public AutoId					Consil	{ get; set; }
	public List<AnalyzerReport>		Results { get; set; }

	public const string				ResourceNamePostfix = "analysis";

	public override string ToString()
	{
		return $"{Release}, Reward={Reward}, Consil={Consil}, Results={Results.Count}";
	}

	public void Read(Reader reader)
	{
		Release			= reader.Read<Urn>();
		Consil			= reader.Read<AutoId>();
		Reward			= reader.Read<AssetAmount>();
		Results			= reader.ReadList(() => new AnalyzerReport
												{
													Analyzer = reader.ReadByte(), 
													Result = reader.Read<AnalysisResult>()
												});
	}

	public void Write(Writer writer)
	{
		writer.Write(Release);
		writer.Write(Consil);
		writer.Write(Reward);
		writer.Write(Results, i =>	{ 
										writer.Write(i.Analyzer);
										writer.Write(i.Result);
									});
	}

//	public Analysis Clone()
//	{
//		return new Analysis {Release	= Release, 
//							 Consil		= Consil,	
//							 ECPayment	= ECPayment.ToArray(),
//							 BYPayment	= BYPayment, 
//							 Results	= Results.Clone() as AnalyzerResult[]};
//	}
}
