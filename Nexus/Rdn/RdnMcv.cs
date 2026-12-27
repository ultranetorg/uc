using System.Net;
using RocksDbSharp;

namespace Uccs.Rdn;

public enum RdnTable : byte
{
	Meta = McvTable.Meta, 
	User = McvTable.User,
	Asset = McvTable.Asset,
	Relatum = McvTable.Relatum,
	DomainName,
	Domain,
	Resource, 
	Release, 
	UserName,
	ResourceName,
}

public enum RdnMetaEntityType : uint
{
	None,
	DomainIdCounter	= MetaEntityType._Last + 1,
	RescourceIdCounter,
}

public class RdnMcv : Mcv
{
	public DomainNameTable			DomainNames;
	public DomainTable				Domains;
	public ResourceTable			Resources;
	public ReleaseTable				Releases;
	public NameIndex				UserNames;
	public ResourceNameIndex		ResourceNames;
	Endpoint[]						GraphIPs;
	Endpoint[]						SeedHubIPs;

	new public Rdn					Net => base.Net as Rdn;

	public RdnMcv()
	{
  	}

	public RdnMcv(Rdn sun, McvSettings settings, string datapath, string databasepath, Endpoint[] baseips, Endpoint[] seedhubips, IClock clock) : base(sun, settings, datapath, databasepath, new RdnGenesis(), clock)
	{
		GraphIPs = baseips;
		SeedHubIPs = seedhubips;
	}

	protected override void CreateTables(string databasepath)
	{
		var dbo	= new DbOptions().SetCreateIfMissing(true)
								 .SetCreateMissingColumnFamilies(true)
								 ;

		//dbo.SetEnv(RocksDbSharp.Native.Instance.rocksdb_create_mem_env());

		var cfs = new ColumnFamilies();
		
		if(RocksDb.TryListColumnFamilies(dbo, databasepath, out var cfn))
		{	
			foreach(var i in cfn)
			{
				cfs.Add(i, new ());
			}
		}
		else
			cfs.Add(ChainFamilyName, new ());

		Rocks = RocksDb.Open(dbo, databasepath, cfs);

		Metas			= new (this);
		Users			= new RdnUserTable(this);
		Assets			= new (this);
		Relatums		= new (this);
		DomainNames		= new (this);
		Domains			= new (this);
		Resources		= new (this);
		Releases		= new (this);
		UserNames		= new (this);
		ResourceNames	= new (this);

		Tables = [Metas, Users, Assets, Relatums, DomainNames, Domains, Resources, Releases, UserNames, ResourceNames];
	}

	protected override void GenesisInitilize(Round round)
	{
	}

	public override Round CreateRound()
	{
		return new RdnRound(this);
	}

	public override Vote CreateVote()
	{
		return new RdnVote(this);
	}

	public override Member CreateGenerator()
	{
		return new RdnGenerator();
	}

	public override CandidacyDeclaration CreateCandidacyDeclaration(AutoId beneficiary)
	{
		return	new RdnCandidacyDeclaration 
				{
					Beneficiary		= beneficiary,
					GraphEndpoints	= GraphIPs,
					SeedHubRdcIPs	= SeedHubIPs
				};

	}

	public IEnumerable<Resource> SearchResources(AutoId domain, string query)
	{
		var d = Domains.Latest(domain);
		
		if(d == null)
			yield break;
		
		var b = Resources.FindBucket(d.Id.Bucket);
		
		if(b == null)
			yield break;
		
		foreach(var i in b.Entries.Where(i => i.Domain == domain && (query == null || i.Name.Contains(query, StringComparison.InvariantCultureIgnoreCase))))
			yield return i;
	}
}
