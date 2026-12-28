using System;
using Uccs.Net;

using TestAutomation.ParamProber;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Checks that the transfer of a domain name to another user with the `domainname s` command works as expected. <br/>
/// - Basic smoke testing: the name belongs to the new owner and keeps its expiration; <br/>
/// - Only the new owner can create a domain with the name, transfer it further or renew it; <br/>
/// - Transfer by a user who does not own the name, failure expected; <br/>
/// - Transfer of a name nobody has acquired, failure expected; <br/>
/// - Transfer to a nonexistent user, exception expected; <br/>
/// - Transfer of a name that already has a domain: the domain stays with its owner; <br/>
/// Each command parameter is input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class DomainNameSecurity : RdnTest
{
	Actor a, b;
	string name = GetUnusedLongDomainName();

	public DomainNameSecurity() : base("Domain Name Security Command Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
		b = CreateActor(topUp: true);

		AcquireDomainName(a, name, 1);
	}

	public override void Logic()
	{
		int expiration = FindDomainName(name).Expiration;

		// Not the owner of the name. Failure expected.
		TransferDomainName(b, name, b.User.Name, ActionOnResult.ExpectFailure);
		AssertOwner(a);

		// Nobody has acquired the name. Failure expected.
		TransferDomainName(a, GetUnusedLongDomainName(), b.User.Name, ActionOnResult.ExpectFailure);

		// The new owner does not exist. Exception expected.
		ExpectException(() => TransferDomainName(a, name, "nonexistent_username"));
		AssertOwner(a);

		// Generic case, smoke testing: `a` passes the name to `b`.
		TransferDomainName(a, name, b.User.Name);
		AssertStatusConfirmedOutput();
		AssertOwner(b);
		Assert(FindDomainName(name).Expiration == expiration, "The transfer changed the expiration of the domain name.");

		// The former owner has no rights to the name anymore. Failure expected.
		TransferDomainName(a, name, a.User.Name, ActionOnResult.ExpectFailure);
		RenewDomainName(a, name, 1, ActionOnResult.ExpectFailure);
		CreateDomain(a, name, 1, ActionOnResult.ExpectFailure);
		AssertOwner(b);
		Assert(FindDomain(name) == null, "The former owner of a domain name created a domain with it.");

		// The new owner creates a domain with the name.
		CreateDomain(b, name, 1);
		Assert(FindDomain(name)?.Owner == b.User.Id, "The new owner of a domain name could not create a domain with it.");

		// The name is passed back. Its domain is a separate entity and stays with the user who created it.
		TransferDomainName(b, name, a.User.Name);
		AssertOwner(a);
		Assert(FindDomain(name).Owner == b.User.Id, "The transfer of a domain name changed the owner of its domain.");
		Assert(FindDomainName(name).Domain == FindDomain(name).Id, "The transfer of a domain name detached its domain.");

		ParamsTest();
	}

	void AssertOwner(Actor expected)
	{
		DomainName n = FindDomainName(name);
		Assert(n.Owner == expected.User.Id, $"The domain name belongs to user {n.Owner}, expected {expected.User.Name} ({expected.User.Id}).");
	}

	void ParamsTest()
	{
		void e(string s, ProbeType pt) => ExpectException(() => NetExec(a.Os, s));
		void foe(string s, ProbeType pt) => ExpectFailureOrException(a.Os, s);

		// The command does not check the name symbols, so a probe is refused either as wrong syntax or as a name nobody has acquired.
		Prober.Probe($"domainname s name={{0}} owner={b.User.Name} by={a.User.Name} aor=retryuntilconfirmed", foe);

		Prober.Probe($"domainname s name={name} owner={{0}} by={a.User.Name} aor=retryuntilconfirmed", e);
		Prober.Probe($"domainname s name={name} owner={b.User.Name} by={{0}} aor=retryuntilconfirmed", e);

		// Probes that start with a plain number are excluded: a number is accepted in place of an enum name.
		Prober.Probe($"domainname s name={name} owner={b.User.Name} by={a.User.Name} aor={{0}}", e, exclude: [ProbeType.Numbers, ProbeType.NumbersSpaced]);

		AssertOwner(a);
	}
}
