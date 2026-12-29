using System;
using Uccs.Net;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// A domain name whose rent has expired can be acquired by another user, and the new owner must get a usable name. <br/>
/// User A acquires a name and creates a domain with it, both for 1 year. More than a year passes. User B acquires
/// the name and creates a domain with it. <br/>
/// Expected to fail until the node is fixed, if the node is at fault: `DomainNameAcquisition` gives an expired
/// name to the new owner but leaves it pointing to the domain of the former owner, and `DomainCreation` refuses
/// a name that already points to a domain.
/// </summary>
[TestType(TestType.TestSet)]
class DomainNameTakeover : RdnTest
{
	Actor a, b;
	string name = GetUnusedLongDomainName();

	public DomainNameTakeover() : base("Domain Name Takeover Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
		b = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		AcquireDomainWithDomainName(a, name, years: 1);

		// The name is rented, so nobody else can take it.
		AcquireDomainName(b, name, 1, ActionOnResult.ExpectFailure);

		// The rent of the name and of the domain expires.
		TimeFastForward(TimeSpan.FromDays(365 + 1));

		// The former owner has lost the name: no renewal, the name must be acquired anew.
		RenewDomainName(a, name, 1, ActionOnResult.ExpectFailure);

		// Another user takes the expired name.
		AcquireDomainName(b, name, 1);
		Assert(FindDomainName(name).Owner == b.User.Id, "The expired domain name does not belong to the user who acquired it.");

		// The former owner has no rights to the name anymore.
		TransferDomainName(a, name, a.User.Name, ActionOnResult.ExpectFailure);

		// The new owner creates a domain with the name. Either outcome ends the transaction, so it is checked rather than awaited.
		TransactionApe t = TransactUntilSettled(b.Os, [new Uccs.Rdn.DomainCreation { Name = name, Years = 1 }], b.User.Name);

		Assert(t.Status == TransactionStatus.Confirmed,
			$"The new owner of an expired domain name cannot create a domain with it: the transaction ended as {t.Status}. " +
			$"The name still points to domain {FindDomainName(name).Domain} of the former owner.");
		Assert(FindDomain(name)?.Owner == b.User.Id, "The domain with the taken over name does not belong to the new owner of the name.");
	}
}
