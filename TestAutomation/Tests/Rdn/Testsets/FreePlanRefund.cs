using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Spacetime that was never paid must not be refunded. <br/>
/// A user on the free plan creates a resource for free, then leaves the free plan by taking a name for
/// 2 years, then deletes the resource. The deletion must not add spacetime to the user's balance. <br/>
/// Expected to fail until the engine is fixed: `Execution.Free` looks only at whether the user is on the
/// free plan now, not at whether the space was paid for.
/// </summary>
[TestType(TestType.TestSet)]
class FreePlanRefund : RdnTest
{
	Actor a;

	public FreePlanRefund() : base("Free Plan Refund Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		string freeDomain = GetUnusedLongDomainName();
		Ura resource = new(freeDomain, "resource");

		long paid = -GetUserActionTokenDiff(a.User.Name, () =>
		{
			AcquireDomainWithDomainName(a, freeDomain, years: 1);
			CreateResource(a, resource.ToString(), $"{Meaning.Raw}{{hex=0102030405}}");
		});
		Assert(paid == 0, $"The user is on the free plan but paid {paid} spacetime.");

		// A name for more than 1 year ends the free plan.
		AcquireDomainWithDomainName(a, GetUnusedLongDomainName(), years: 2);
		Assert(!FindUser(a.User.Name).Free, "The user is still on the free plan after taking a name for 2 years.");

		long refund = GetUserActionTokenDiff(a.User.Name, () => DeleteResource(a, resource));
		Assert(refund == 0, $"The user got {refund} spacetime back for a resource that was created for free.");
	}
}
