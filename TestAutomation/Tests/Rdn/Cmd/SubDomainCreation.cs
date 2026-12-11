using System;
using Uccs.Net;

using TestAutomation.ParamProber;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Tests subdomain creation command `domain c`. Basic smoke testing; Nested sub-domains; Command parameters input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class SubDomainCreation : RdnTest
{
	string domain = GetUnusedLongDomainName();
	string subdomain = "subdomain";

	User u;

	public SubDomainCreation() : base("Sub Domain Creation Command Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		u = CreateUserAccount(Oses[1], topUp: true);
		AcquireDomainWithDomainName(Oses[1], domain, u.Name, 1);
	}

	public override void Logic()
	{
		CreateSubDomain($"{subdomain}.{domain}");

		// Nested sub-domains
		CreateSubDomain($"subsub.{subdomain}.{domain}");
		CreateSubDomain($"subsub.subsub.{subdomain}.{domain}");

		ParamsTest();
	}

	/// <summary> A subdomain needs its own domain name, acquired by the owner of the parent domain name. </summary>
	void CreateSubDomain(string name)
	{
		AcquireDomainName(Oses[1], name, u.Name, 1);
		NetExec(Oses[1], $"domain c name={name} for={u.Name} by={u.Name} years=1 aor=retryuntilconfirmed");
		AssertStatusConfirmedOutput();
	}

	void ParamsTest()
	{
		void a(string s, ProbeType pt) { ExpectException(() => NetExec(Oses[1], s)); };

		Prober.Probe($"domain c name={subdomain}.{domain} for={{0}} by={u.Name} years=1", a);
		Prober.Probe($"domain c name={subdomain}.{domain} for={u.Name} by={{0}} years=1", a);
		Prober.Probe($"domain c name={subdomain}.{domain} for={u.Name} by={u.Name} years={{0}}", a);
		Prober.Probe($"domain c name={subdomain}.{domain} for={u.Name} by={u.Name} years=1 aor={{0}}", a);
	}
}
