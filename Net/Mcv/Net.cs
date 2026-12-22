using System.Net;
using System.Reflection;

namespace Uccs.Net;

public enum Zone : ushort
{
	None, 
	Simulation	= 02_000, 
	Virtual		= 03_000, 
	TA			= 04_000,
	Main		= 10_000,
	Test		= 11_000,
	Developer0	= 50_000,
}

public enum KnownProtocol : ushort
{
	Iccp		= 000,
	SystemApi	= 900,
	Rdn			= 001,
	RdnApi		= 501,
	Fair		= 002,
	FairApi		= 502,
	//Api			= 900,
}

public class Port
{
	public static ushort	Map(Zone zone, KnownProtocol system) => (ushort)(zone + (ushort)system);
}

public abstract class Net
{
	public const string					Postfix = $".{Icn.Root}";

	public abstract string				Address { get; }
	public abstract string				Name { get; }
	public abstract string				Title { get; }
	public abstract	Zone				Zone { get; }
	public abstract ushort				PpiPort { get; }
	public abstract ushort				ApiPort { get; }
	public Constructor					Constructor = new ();

	public IPAddress[]					Initials;
	public static readonly IPAddress[]	UOInitials = @"	
														168.119.54.200
														206.245.167.28
														103.214.71.53
														162.35.243.129
														86.107.168.171
														31.207.4.76
													 "
													.Split(['\r', '\n', '\t', ' '], StringSplitOptions.RemoveEmptyEntries)
													.Select(IPAddress.Parse)
													.ToArray();

	public static readonly IPAddress[]	VirtualInitials	=	[	
																new([192, 168, 88, 100]),
																new([192, 168, 88, 101]),
																new([192, 168, 88, 102]),
																new([192, 168, 88, 103]),
																new([192, 168, 88, 104]),
																new([192, 168, 88, 105]),
																new([192, 168, 88, 106]),
																//new([192, 168, 88, 107]),
																//new([192, 168, 88, 108]),
																//new([192, 168, 88, 109]),
																//new([192, 168, 88, 110]),
																//new([192, 168, 88, 111]),
																//new([192, 168, 88, 112]),
																//new([192, 168, 88, 113]),
																//new([192, 168, 88, 114]),
																//new([192, 168, 88, 115]),
															];
	public override string ToString()
	{
		return Address;
	}

	public static string ToCanonical(string address)
	{
		if(address == Icn.Root || address == null || address == string.Empty)
			return Icn.Root;

 		if(!address.EndsWith(Postfix))
			return $"{address}{Postfix}";

		return address;
	}

	public static bool Equal(string x, string y)
	{
		if(x == null || x == string.Empty)
			x = Icn.Root;

		if(y == null || y == string.Empty)
			y = Icn.Root;

		var i = x.LastIndexOf(Postfix, StringComparison.InvariantCultureIgnoreCase);
		var j = y.LastIndexOf(Postfix, StringComparison.InvariantCultureIgnoreCase);

		if((i != -1 && i == x.Length - Postfix.Length) || (j != -1 && j == y.Length - Postfix.Length))
			return string.Compare(x, 0, y, 0, Math.Min(Math.Max(i, j), Math.Min(x.Length, y.Length)), true) == 0;
		else
			return string.Compare(x, 0, y, 0, Math.Min(x.Length, y.Length), true) == 0;
	}

}

public abstract class McvNet : Net
{
	public int									P									{get; protected set;} = 6; /// pitch

	public const long							IdealRoundsPerSecond				= 1;
	public const long							IdealRoundsPerDay					= IdealRoundsPerSecond * 60*60*24;
	public const int							OutworldTransactionsMaximum			= 1000;
	public const int							PoWLength							= 32;
	public int									FreeSpaceMaximum					{get; protected set;}
	public ushort								PoWDifficulity						{get; protected set;}
	public int									EntityLength						{get; protected set;}

 	public Cryptography							Cryptography						{get; protected set;}
	public int									CandidatesMaximum					{get; protected set;}
	public int									MembersMaximum						{get; protected set;}
	public int									AffectedsMaximum					{get; protected set;}
	public Time									OutworldVerificationDurationLimit	{get; protected set;}
	
	public long									InitialSpaceMaximum					{get; protected set;}
	public long									InitialSpacetimeSupply				{get; protected set;}
	
	public long									OperationsPerRoundMaximum			{get; protected set;}
	public int									OperationsPerTransactionMaximum		=> (int)OperationsPerRoundMaximum/MembersMaximum; /// Not more than 256, see OperationId.Oi
	public long									InitialOperationEnergyRatingCost	{get; protected set;}
	public long									CandidacyDeclarationRatingCost		{get; protected set;}
	public long									AssetCost							{get; protected set;}

	public readonly string						Father0Name = "f000000000";
	public readonly AutoId						Father0Id = new (1);
	public readonly PublicKey					Father0Key = new ("0000000AD6AFF35CF87E04E457A9395EAB7397D335C5B530F8CDBC9BD66EDF4D".FromHex());
	public Endpoint								Father0EP;

	public Dictionary<string, (byte Id, Type Type, Type IdType)>		Tables { get; protected set; }

	public McvNet()
	{
		FreeSpaceMaximum					= 0;
		PoWDifficulity						= 172;
		EntityLength						= 100;

 		Cryptography						= Cryptography.Mcv;
		CandidatesMaximum					= 1000 * 10;
		MembersMaximum						= 1000;
		AffectedsMaximum					= 100_000;
		OutworldVerificationDurationLimit	= Time.FromHours(1);
		
		InitialSpaceMaximum					= 128L * 1024*1024*1024; 
		InitialSpacetimeSupply				= InitialSpaceMaximum * 365 * Mcv.EntityRentYearsMax; 
		
		OperationsPerRoundMaximum			= 100_000;
		InitialOperationEnergyRatingCost	= 1;
		CandidacyDeclarationRatingCost		= 1000;
		AssetCost							= 1_000_000_000;

		Constructor.Register<Operation>(Assembly.GetExecutingAssembly(), typeof(OperationClass), i => i);
	}
}
