using System;
using Uccs.Net;

using TestAutomation.ParamProber;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Checks that prolongation of a domain name rent with the `domainname r` command works as expected. <br/>
/// - Basic smoke testing: the expiration moves by the renewed period, the fee is the same as for acquisition; <br/>
/// - Renewal by a user who does not own the name, failure expected; <br/>
/// - Renewal of a name nobody has acquired, failure expected; <br/>
/// - Renewal that would leave 10 or more years of rent ahead, failure expected; <br/>
/// - Rent period out of range, exception expected; <br/>
/// - Renewal of an expired name, failure expected; <br/>
/// Each command parameter is input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class DomainNameRenew : RdnTest
{
	const int YearDays = 365;

	Actor a, b;
	string name = GetUnusedLongDomainName(); // More than 10 symbols: 1000 spacetime per year off the free plan.
	string expiring = GetUnusedLongDomainName();

	public DomainNameRenew() : base("Domain Name Renewal Command Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
		b = CreateActor(topUp: true);

		AcquireDomainName(a, name, 1);
		AcquireDomainName(a, expiring, 1);
	}

	public override void Logic()
	{
		int acquired = FindDomainName(name).Expiration;

		// Generic case, smoke testing. The user is on the free plan and renews for 1 year, so pays nothing.
		long paid = Pay(a, name, 1);
		AssertStatusConfirmedOutput();
		Assert(paid == 0, $"A user on the free plan paid {paid} for a renewal for 1 year.");
		AssertYearsAdded(acquired, 1);

		// More than 1 year: the user leaves the free plan here and pays from now on.
		paid = Pay(a, name, 2);
		Assert(paid == 2_000, $"Renewal of a name longer than 10 symbols for 2 years cost {paid}, expected 2000.");
		Assert(!FindUser(a.User.Name).Free, "A user is still on the free plan after renewing a name for 2 years.");
		AssertYearsAdded(acquired, 3);

		// Not the owner of the name. Failure expected.
		RenewDomainName(b, name, 1, ActionOnResult.ExpectFailure);

		// Nobody has acquired the name. Failure expected.
		RenewDomainName(a, GetUnusedLongDomainName(), 1, ActionOnResult.ExpectFailure);

		// Rent period out of the [1..10] years range. Exception expected.
		ExpectException(() => RenewDomainName(a, name, 0));
		ExpectException(() => RenewDomainName(a, name, (uint)Mcv.EntityRentYearsMax + 1));

		// The rent ahead must stay under 10 years. 4 years are ahead now, so 6 more is too long. Failure expected.
		RenewDomainName(a, name, 6, ActionOnResult.ExpectFailure);
		AssertYearsAdded(acquired, 3);

		// 5 more years make 9 years ahead, which is allowed.
		paid = Pay(a, name, 5);
		Assert(paid == 5_000, $"Renewal of a name longer than 10 symbols for 5 years cost {paid}, expected 5000.");
		AssertYearsAdded(acquired, 8);

		// 9 years are ahead now, so even 1 more is too long. Failure expected.
		RenewDomainName(a, name, 1, ActionOnResult.ExpectFailure);
		AssertYearsAdded(acquired, 8);

		ParamsTest();

		// The other name was taken for 1 year and has expired. Failure expected.
		int before = FindDomainName(expiring).Expiration;
		TimeFastForward(TimeSpan.FromDays(YearDays + 1));
		RenewDomainName(a, expiring, 1, ActionOnResult.ExpectFailure);
		Assert(FindDomainName(expiring).Expiration == before, "A refused renewal changed the expiration of an expired name.");
	}

	/// <summary> Renews the name and returns the spacetime the user paid for it. </summary>
	long Pay(Actor actor, string name, uint years)
	{
		return -GetSpacetimeDiff(actor.User.Name, () => RenewDomainName(actor, name, years));
	}

	/// <summary> Checks that the name now expires the given number of years later than right after acquisition. </summary>
	void AssertYearsAdded(int acquiredExpiration, int years)
	{
		int added = FindDomainName(name).Expiration - acquiredExpiration;
		Assert(added == years * YearDays, $"The expiration of the name moved by {added} days in total, expected {years * YearDays}.");
	}

	void ParamsTest()
	{
		void e(string s, ProbeType pt) => ExpectException(() => NetExec(a.Os, s));
		void foe(string s, ProbeType pt) => ExpectFailureOrException(a.Os, s);

		int before = FindDomainName(name).Expiration;

		// The command does not check the name symbols, so a probe is refused either as wrong syntax or as a name nobody has acquired.
		Prober.Probe($"domainname r name={{0}} years=1 by={a.User.Name} aor=retryuntilconfirmed", foe);

		Prober.Probe($"domainname r name={name} years={{0}} by={a.User.Name} aor=retryuntilconfirmed", e);
		Prober.Probe($"domainname r name={name} years=1 by={{0}} aor=retryuntilconfirmed", e);

		// Probes that start with a plain number are excluded: a number is accepted in place of an enum name.
		Prober.Probe($"domainname r name={name} years=1 by={a.User.Name} aor={{0}}", e, exclude: [ProbeType.Numbers, ProbeType.NumbersSpaced]);

		Assert(FindDomainName(name).Expiration == before, "The domain name was renewed by a probe command.");
	}
}
