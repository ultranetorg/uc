using System;

using Uccs.Net;
using Uccs.Fair;

using TestAutomation.ParamProber;

namespace TestAutomation.Tests.Fair;

/// <summary>
/// - Smoke test. <br/> 
/// - Case with non-existent site id, exception expected. <br/> 
/// - Command params input-tested.
/// </summary>
[TestType(TestType.CommandLine)]
class StoreEntity : FairTest
{
	Actor a;
	public StoreEntity() : base("Site Entity Command Test") { }

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
		CreateStore(a, "Site", 1);
	}

	public override void Logic()
	{
		//FairAccount fa = FindFairAccount(a!.aa);

		// Smoke test.
		FairUser fu = FindFairUser(a.User.Name);
		NetExec(a.Os, $"store e id={fu.ModeratedStores[0]}");

		// Non-existent site id.
		ExpectException(() => NetExec(Oses[1], $"store e id=1234567"));

		ParamsTest();
	}

	void ParamsTest()
	{
		void a(string s, ProbeType pt) { ExpectException(() => NetExec(Oses[1], s)); }

		string fmtcmd = $"store e id={{0}}";
		Prober.Probe(fmtcmd, a);

	}
}

