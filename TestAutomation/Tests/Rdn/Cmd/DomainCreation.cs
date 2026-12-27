using System;
using System.Collections.Generic;
using Uccs.Net;

using TestAutomation.ParamProber;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Checks that domain creation with the `domain c` command works as expected. <br/>
/// A domain can only be created by the owner of its domain name, once per name: <br/>
/// - Creation with a name nobody has acquired, failure expected; <br/>
/// - Creation with a name owned by another user, failure expected; <br/>
/// - Creation by the name owner: the domain belongs to the owner and the name points to the domain; <br/>
/// - Second domain with the same name, failure expected; <br/>
/// - Invalid names and rent periods, exception expected; <br/>
/// - Creation with an expired name, failure expected; <br/>
/// Each command parameter is input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class DomainCreation : RdnTest
{
	Actor a1, a2;
	string longDomainName = GetUnusedLongDomainName();
	string shortDomainName = "qwertyb";
	string probeDomainName = GetUnusedLongDomainName();
	string expiringDomainName = GetUnusedLongDomainName();

	public DomainCreation() : base("Domain Creation Command Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a1 = CreateActor(topUp: true);
		a2 = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		// Nobody has acquired the name yet. Failure expected.
		CreateDomain(a1, longDomainName, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomain(longDomainName) == null, "A domain was created with a name that nobody has acquired.");

		AcquireDomainName(a1, longDomainName, 1);

		// The name belongs to another user. Failure expected.
		CreateDomain(a2, longDomainName, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomain(longDomainName) == null, "A domain was created by a user who does not own its name.");

		// The owner of the name creates the domain.
		CreateDomain(a1, longDomainName, 1);
		AssertStatusConfirmedOutput();

		Domain d = FindDomain(longDomainName);
		DomainName n = FindDomainName(longDomainName);
		Assert(d != null, "The domain was not created.");
		Assert(d.Owner == a1.User.Id, "The domain does not belong to the user who created it.");
		Assert(n.Domain == d.Id, "The domain name does not point to the domain created with it.");
		// Both were taken for 1 year on the same day.
		Assert(d.Expiration == n.Expiration, $"The domain expires on day {d.Expiration}, its name on day {n.Expiration}.");

		// The name already has a domain. Failure expected, for the owner as well as for anyone else.
		CreateDomain(a1, longDomainName, 1, ActionOnResult.ExpectFailure);
		CreateDomain(a2, longDomainName, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomain(longDomainName).Owner == a1.User.Id, "The domain changed its owner.");

		// A domain with a short name.
		AcquireDomainName(a2, shortDomainName, 1);
		CreateDomain(a2, shortDomainName, 1);
		Assert(FindDomain(shortDomainName)?.Owner == a2.User.Id, "The domain with a short name was not created.");

		// Attempt to create a domain by nonexistent user. Exception expected.
		ExpectException(() => CreateDomain(a2.Os, GetUnusedLongDomainName(), "bludauserdumass", 1, ActionOnResult.ExpectFailure));

		AcquireDomainName(a1, probeDomainName, 1);

		// Rent period out of the [1..10] years range. Exception expected.
		ExpectException(() => CreateDomain(a1, probeDomainName, 0));
		ExpectException(() => CreateDomain(a1, probeDomainName, (uint)Mcv.EntityRentYearsMax + 1));

		// Not allowed symbols in the name. Exception expected.
		ExpectException(() => CreateDomain(a1, "bad_name", 1));
		ExpectException(() => CreateDomain(a1, "~badname", 1));

		// Name longer than the allowed maximum. Exception expected.
		ExpectException(() => CreateDomain(a1, new string('q', DomainName.LengthMaximum + 1), 1));

		// @Fix: https://www.notion.so/Inability-to-create-a-domain-with-a-huge-name-1cb4e2aecdb98028a15eeba2ac88b997?pvs=4
		// Huge 2MB domain name. Exception expected.
		ExpectException(() => CreateDomain(a1, new string('q', 2 * 1024 * 1024), 1));

		// Empty domain name. Exception expected.
		ExpectException(() => CreateDomain(a1.Os, "\"\"", a1.User.Name, 1));

		Assert(FindDomain(probeDomainName) == null, "A domain was created by a command that was expected to be refused.");

		ParamsTest();

		// The name expires before its owner creates a domain with it. Failure expected.
		AcquireDomainName(a2, expiringDomainName, 1);
		TimeFastForward(TimeSpan.FromDays(365 + 1));
		CreateDomain(a2, expiringDomainName, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomain(expiringDomainName) == null, "A domain was created with an expired name.");
	}

	void ParamsTest()
	{
		void a(string s, ProbeType pt) => ExpectException(() => NetExec(a1.Os, s));
		void f(string s, ProbeType pt) => NetExec(a1.Os, s.Replace(Aor(ActionOnResult.RetryUntilConfirmed), Aor(ActionOnResult.ExpectFailure)));

		// These probes are valid domain names, so the command is accepted and then fails because nobody has acquired the name.
		Dictionary<ProbeType, Action<string, ProbeType>> validNames = new()
		{
			{ProbeType.Numbers, f},
			{ProbeType.NumbersBig, f},
			{ProbeType.ShortAccountAddress, f},
		};

		// The spaced probes are cut at the first space, which leaves either a valid name or a name with capital letters.
		string fmtcmd = $"domain c name={{0}} by={a1.User.Name} years=1 aor=retryuntilconfirmed";
		Prober.Probe(fmtcmd, a, validNames, exclude: [ProbeType.LatinSpaced, ProbeType.NumbersSpaced]);

		fmtcmd = $"domain c name={probeDomainName} by={{0}} years=1 aor=retryuntilconfirmed";
		Prober.Probe(fmtcmd, a);

		fmtcmd = $"domain c name={probeDomainName} by={a1.User.Name} years={{0}} aor=retryuntilconfirmed";
		Prober.Probe(fmtcmd, a);

		// Probes that start with a plain number are excluded: a number is accepted in place of an enum name.
		fmtcmd = $"domain c name={probeDomainName} by={a1.User.Name} years=1 aor={{0}}";
		Prober.Probe(fmtcmd, a, exclude: [ProbeType.Numbers, ProbeType.NumbersSpaced]);

		Assert(FindDomain(probeDomainName) == null, "A domain was created by a probe command.");
	}
}
