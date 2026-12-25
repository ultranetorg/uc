using System.Net;
using System.Reflection;

namespace Uccs.Rdn;

public abstract class Rdn : McvNet
{
	public override	string						Address						=> Icn.Root;
	public override	string						Name						=> "rdn";
	public override	string						Title						=> "RDN";
	public override ushort						PpiPort						=> Port.Map(Zone, KnownProtocol.Rdn);
	public override ushort						ApiPort						=> Port.Map(Zone, KnownProtocol.RdnApi);
	public int									MigrationEnergyCost			=> 1000;
	public int									PriorityDomainNamesCount	=> 3617993;
	public override long						ReservedSpacetimeSupply		=> InitialSpacetimeSupply / 10;
	public long									MigrationReward				=> ReservedSpacetimeSupply / PriorityDomainNamesCount;

	public static readonly IPAddress[]			LocalInitials = Enumerable.Range(0, 16).Select(i => new IPAddress([127, 1, 0, (byte)i])).ToArray();

 	public static readonly Rdn					Any			= new AnyRdn();
 	public static readonly Rdn					Simulated	= new SimulationRdn();
 	public static readonly Rdn					Virtual		= new VirtualRdn();
 	public static readonly Rdn					Test		= new TestRdn();
 	public static readonly Rdn					Developer0	= new Developer0Rdn();
 	public static readonly Rdn					TA			= new TaRdn();
	public static readonly Rdn					Main		= null;

	public static Rdn							ByZone(Zone zone) => new Rdn[]{Simulated, Virtual, Developer0, Test, TA}.First(i => i.Zone == zone);

	public Rdn()
	{
		FreeSpaceMaximum = 4096;

		Tables = Enum.GetValues<RdnTable>().SkipLast(2).ToDictionary(i => i.ToString(), i => {
																								var t = GetType().Assembly.GetType($"{GetType().Namespace}.{i}Table") ?? typeof(McvTable).Assembly.GetType($"{typeof(McvTable).Namespace}.{i}Table");
																								
																								return ((byte)i, t,t.BaseType.GetGenericArguments()[0]);
																							 });

		Constructor.Register<EntityId>([typeof(AutoId), typeof(StringId)]);
		Constructor.Register<Operation>(Assembly.GetExecutingAssembly(), typeof(RdnOperationClass), i => i, overwrite: true);
	}
}

public class AnyRdn : Rdn
{	
	public override	Zone	Zone => Zone.None;
	
	public AnyRdn()
	{
	}
}

public class SimulationRdn : Rdn
{	
	public override	Zone	Zone => Zone.Simulation;
	
	public SimulationRdn()
	{
		Initials			= LocalInitials;
		Father0EP			= new(Initials[0], PpiPort);
		Cryptography		= Cryptography.No;
		AffectedsMaximum	= 10;
		MembersMaximum		= 4;
	}
}

public class VirtualRdn : Rdn
{
	public override	Zone	Zone => Zone.Virtual;

	public VirtualRdn()
	{
		Initials		= VirtualInitials;
 		Father0EP		= new(VirtualInitials[0], PpiPort);
	}
}

public class Developer0Rdn : Rdn
{
	public override	Zone	Zone => Zone.Developer0;

	public Developer0Rdn()
	{
		var z = Test;

		Initials	= z.Initials;
 		Father0EP	= z.Father0EP;
	}
}

public class TestRdn : Rdn
{
	public override	Zone	Zone => Zone.Test;

	public TestRdn()
	{
		Initials	= UOInitials;
 		Father0EP	= new(Initials[0], PpiPort);
	}
}

public class TaRdn : Rdn
{	
	public override	Zone	Zone => Zone.TA;
	
	public TaRdn()
	{
		Initials		= LocalInitials;
		Father0EP		= new(Initials[0], PpiPort);
	}
}
