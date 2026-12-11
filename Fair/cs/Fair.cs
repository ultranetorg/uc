using System.Net;
using System.Reflection;

namespace Uccs.Fair;

public abstract class Fair : McvNet
{
	public override	string						Address => $"fair";
	public override	string						Name => "fair";
	public override	string						Title => "Fair";
	public override ushort						PpiPort => Port.Map(Zone, KnownProtocol.Fair);
	public override ushort						ApiPort => Port.Map(Zone, KnownProtocol.FairApi);
	public int									OutworldVerificationEnergyCost = 100;

	public const int							FileLengthMaximum = 1024*1024;
	public const ushort							PostLengthMaximum = 65535;
	public const ushort							TitleLengthMaximum = 64;
	public const ushort							SloganLengthMaximum = 128;
 		
	public ushort								WebPort = 1080;

	public static readonly IPAddress[]			LocalInitials = Enumerable.Range(100, 16).Select(i => new IPAddress([127, 1, 0, (byte)i])).ToArray();

 	public static AnyFair						Any = new AnyFair();
 	public static SimulationFair				Simulated = new ();
 	public static readonly VirtualFair			Virtual = new ();
 	public static readonly TestFair				Test = new ();
 	public static readonly Developer0Fair		Developer0 = new ();
 	public static readonly TaFair				TA = new TaFair();
	public static readonly Fair					Main = null;

	public static Fair							ByZone(Zone name) => new Fair[]{Simulated, Virtual, Developer0, Test, TA}.First(i => i.Zone == name);
	
	public Fair()
	{
		Tables = Enum.GetValues<FairTable>().SkipLast(4).ToDictionary(i => i.ToString(), i =>	{
																									var t = typeof(Fair).Assembly.GetType($"{typeof(Fair).Namespace}.{i}Table") ?? typeof(McvTable).Assembly.GetType($"{typeof(McvTable).Namespace}.{i}Table");
																								
																									return ((byte)i, t,t.BaseType.GetGenericArguments()[0]);
																								});

		Constructor.Register<EntityId>([typeof(AutoId), typeof(StringId)]);
		Constructor.Register<Operation>(Assembly.GetExecutingAssembly(), typeof(FairOperationClass), i => i);
	}
}

public class AnyFair : Fair
{	
	public override	Zone	Zone => Zone.None;
	
	public AnyFair()
	{
	}
}

public class SimulationFair : Fair
{	
	public override	Zone	Zone => Zone.Simulation;
	
	public SimulationFair()
	{
		Initials					= LocalInitials;
		Father0EP					= new (LocalInitials[0], PpiPort);
		Cryptography				= Cryptography.No;
		AffectedsMaximum			= 10;
		PoWDifficulity				= 0;

	}
}

public class VirtualFair : Fair
{
	public override	Zone	Zone => Zone.Virtual;

	public VirtualFair()
	{
		Initials		= VirtualInitials;
 		Father0EP		= new(Initials[0], PpiPort);
		PoWDifficulity	= 0;
	}
}

public class Developer0Fair : Fair
{
	public override	Zone		Zone => Zone.Developer0;

	public Developer0Fair()
	{
		Initials	= Test.Initials;
 		Father0EP	= Test.Father0EP;
	}
}

public class TestFair : Fair
{
	public override	Zone		Zone => Zone.Test;

	public TestFair()
	{
		Initials	= UOInitials;
 		Father0EP	= new (Initials[0], PpiPort);
	}
}

public class TaFair : Fair
{	
	public override	Zone	Zone => Zone.TA;
	
	public TaFair()
	{
		Initials		= LocalInitials;
		Father0EP		= new (LocalInitials[0], PpiPort);
		PoWDifficulity	= 0;
	}
}
