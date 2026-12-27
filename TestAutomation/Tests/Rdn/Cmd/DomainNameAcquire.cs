using System;
using System.Linq;
using Uccs.Net;

using TestAutomation.ParamProber;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Checks that domain name acquisition with the `domainname a` command works as expected. <br/>
/// - Basic smoke testing: the name belongs to the user who acquired it and has no domain yet; <br/>
/// - A name that is already taken, by another user or by the same one, failure expected; <br/>
/// - A name reserved for the owner of a web domain, exception expected; <br/>
/// - Invalid names and rent periods, exception expected; the longest allowed name; <br/>
/// - Subdomain names: only the owner of the parent name can acquire them; <br/>
/// - Rent fee: nothing on the free plan, then 10,000,000 * years / length^4 spacetime, where length is capped at 10; <br/>
/// Each command parameter is input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class DomainNameAcquire : RdnTest
{
	const int YearDays = 365;

	Actor a, b;
	string name = GetUnusedLongDomainName();

	public DomainNameAcquire() : base("Domain Name Acquisition Command Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
		b = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		// Generic case, smoke testing.
		AcquireDomainName(a, name, 1);
		AssertStatusConfirmedOutput();

		DomainName n = FindDomainName(name);
		Assert(n != null, "The domain name was not acquired.");
		Assert(n.Owner == a.User.Id, "The domain name does not belong to the user who acquired it.");
		Assert(n.Domain == null, "A newly acquired domain name already points to a domain.");
		Assert(FindDomain(name) == null, "Acquiring a domain name created a domain.");
		Assert((FindUser(a.User.Name) as RdnUser).DomainNames.Any(i => i.Text == name), "The domain name is not listed among the names of its owner.");

		// The name is taken: neither another user nor the owner can acquire it again. Failure expected.
		AcquireDomainName(b, name, 1, ActionOnResult.ExpectFailure);
		AcquireDomainName(a, name, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomainName(name).Owner == a.User.Id, "The domain name changed its owner.");
		Assert(FindDomainName(name).Expiration == n.Expiration, "A refused acquisition changed the expiration of the domain name.");

		// A name of a known web domain can only be migrated by the owner of that web domain. Exception expected.
		ExpectException(() => AcquireDomainName(a, "google", 1));

		// Not allowed symbols in the name. Exception expected.
		ExpectException(() => AcquireDomainName(a, "bad_name", 1));
		ExpectException(() => AcquireDomainName(a, "~badname", 1));

		// Empty name. Exception expected.
		ExpectException(() => AcquireDomainName(a, "\"\"", 1));

		// Name length: the maximum is allowed, one symbol more is not.
		string longest = new('q', DomainName.LengthMaximum);
		AcquireDomainName(b, longest, 1);
		Assert(FindDomainName(longest)?.Owner == b.User.Id, $"A name of {DomainName.LengthMaximum} symbols was not acquired.");
		ExpectException(() => AcquireDomainName(b, longest + "q", 1));

		// Rent period out of the [1..10] years range. Exception expected.
		string unused = GetUnusedLongDomainName();
		ExpectException(() => AcquireDomainName(a, unused, 0));
		ExpectException(() => AcquireDomainName(a, unused, (uint)Mcv.EntityRentYearsMax + 1));
		Assert(FindDomainName(unused) == null, "A domain name was acquired by a command that was expected to be refused.");

		SubdomainNames();
		Fees();
		ParamsTest();
	}

	/// <summary> A subdomain name can be acquired only by the owner of its parent name. </summary>
	void SubdomainNames()
	{
		// Not the owner of the parent name. Failure expected.
		AcquireDomainName(b, $"sub.{name}", 1, ActionOnResult.ExpectFailure);

		// The parent name does not exist. Failure expected.
		AcquireDomainName(a, $"sub.{GetUnusedLongDomainName()}", 1, ActionOnResult.ExpectFailure);

		AcquireDomainName(a, $"sub.{name}", 1);
		Assert(FindDomainName($"sub.{name}")?.Owner == a.User.Id, "The owner of the parent name did not get the subdomain name.");

		// Nested subdomain name: its parent is the subdomain name.
		AcquireDomainName(b, $"subsub.sub.{name}", 1, ActionOnResult.ExpectFailure);
		AcquireDomainName(a, $"subsub.sub.{name}", 1);
		Assert(FindDomainName($"subsub.sub.{name}")?.Owner == a.User.Id, "The owner of the parent name did not get the nested subdomain name.");
	}

	/// <summary>
	/// A new user is on the free plan and pays nothing for a name taken for 1 year, whatever its length.
	/// Taking a name for more than 1 year ends the free plan. From then on every name costs
	/// 10,000,000 * years / length^4 spacetime, rounded down, where a length above 10 counts as 10.
	/// </summary>
	void Fees()
	{
		// Free plan: both users have only taken names for 1 year so far.
		Assert(Pay(b, "xk4q", 1) == 0, "A user on the free plan paid for a name taken for 1 year.");
		Assert(FindUser(b.User.Name).Free, "A user left the free plan after taking names for 1 year only.");

		// More than 1 year: `a` leaves the free plan here and pays from now on.
		long paid = Pay(a, "7q", 2);
		Assert(paid == 1_250_000, $"2 symbols for 2 years cost {paid}, expected 1250000."); // 10,000,000 * 2 / 2^4
		Assert(!FindUser(a.User.Name).Free, "A user is still on the free plan after taking a name for 2 years.");

		paid = Pay(a, "zq9", 1);
		Assert(paid == 123_456, $"3 symbols for 1 year cost {paid}, expected 123456."); // 10,000,000 / 3^4, rounded down.

		paid = Pay(a, "q7zk", 1);
		Assert(paid == 39_062, $"4 symbols for 1 year cost {paid}, expected 39062."); // 10,000,000 / 4^4, rounded down.

		paid = Pay(a, "qzxkvjwqzx", 1);
		Assert(paid == 1_000, $"10 symbols for 1 year cost {paid}, expected 1000."); // 10,000,000 / 10^4

		// Longer names cost the same as a name of 10 symbols.
		paid = Pay(a, GetUnusedLongDomainName(), 1);
		Assert(paid == 1_000, $"More than 10 symbols for 1 year cost {paid}, expected 1000.");

		// The longest allowed rent period.
		string tenYears = GetUnusedLongDomainName();
		paid = Pay(a, tenYears, (uint)Mcv.EntityRentYearsMax);
		Assert(paid == 10_000, $"More than 10 symbols for 10 years cost {paid}, expected 10000.");

		// Names taken on the same day for 1 and for 10 years expire 9 years apart.
		string oneYear = GetUnusedLongDomainName();
		AcquireDomainName(a, oneYear, 1);
		int apart = FindDomainName(tenYears).Expiration - FindDomainName(oneYear).Expiration;
		Assert(apart == 9 * YearDays, $"Names taken for 1 and for 10 years expire {apart} days apart, expected {9 * YearDays}.");
	}

	/// <summary> Acquires the name and returns the spacetime the user paid for it. </summary>
	long Pay(Actor actor, string name, uint years)
	{
		return -GetSpacetimeDiff(actor.User.Name, () => AcquireDomainName(actor, name, years));
	}

	void ParamsTest()
	{
		void e(string s, ProbeType pt) => ExpectException(() => NetExec(a.Os, s));
		void f(string s, ProbeType pt) => NetExec(a.Os, s.Replace(Aor(ActionOnResult.RetryUntilConfirmed), Aor(ActionOnResult.ExpectFailure)));

		string unused = GetUnusedLongDomainName();

		// Probes that are valid and available domain names are excluded: acquiring them is not an error.
		// The spaced probes are cut at the first space, which leaves either a valid name or a name with capital letters.
		// The decimal number is a subdomain name whose parent name does not exist, so the command is accepted and then fails.
		Prober.Probe($"domainname a name={{0}} years=1 by={a.User.Name} aor=retryuntilconfirmed", e,
			new() { {ProbeType.NumberDecimal, f} },
			exclude: [ProbeType.Numbers, ProbeType.NumbersBig, ProbeType.ShortAccountAddress, ProbeType.LatinSpaced, ProbeType.NumbersSpaced]);

		Prober.Probe($"domainname a name={unused} years={{0}} by={a.User.Name} aor=retryuntilconfirmed", e);
		Prober.Probe($"domainname a name={unused} years=1 by={{0}} aor=retryuntilconfirmed", e);

		// Probes that start with a plain number are excluded: a number is accepted in place of an enum name.
		Prober.Probe($"domainname a name={unused} years=1 by={a.User.Name} aor={{0}}", e, exclude: [ProbeType.Numbers, ProbeType.NumbersSpaced]);

		Assert(FindDomainName(unused) == null, "A domain name was acquired by a probe command.");
	}
}
