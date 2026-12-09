using Uccs;
using Uccs.Net;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// An analysis with a negative reward must not create energy or spacetime (security review E1). <br/>
/// `AnalysisResultUpdation` adds the reward to the signer (an analyzer) and subtracts it from the owner of the
/// analysis resource's domain, and only that owner is checked for a negative balance. With a negative reward the
/// payment is reversed: the domain owner gains, and the signer goes below zero unchecked. <br/>
/// - A domain owner stores an analysis with negative rewards, larger than the analyzer's balance. <br/>
/// - Either that is rejected, or the analyzer's result report fails and no balance changes. <br/>
/// - A positive reward still moves energy and spacetime from the domain owner to the analyzer, creating nothing. <br/>
/// While E2 is open (a report changes the cached analysis data during the earlier executions of the transaction),
/// no reward is paid at all, positive or negative: the first step then fails only because the report is confirmed,
/// and the second because the domain owner pays nothing.
/// </summary>
[TestType(TestType.Generic)]
class NegativeAnalysisReward : RdnTest
{
	const long Excess = 1_000_000_000;	// How far below zero the negative reward would push the analyzer.
	const long Reward = 1_000;			// A normal reward, within the domain owner's balance.

	const string Council			= "consil";
	const string NegativeRequest	= "negative";
	const string PositiveRequest	= "positive";

	readonly string domain = GetUnusedLongDomainName();

	Actor owner;	// Owns the domain that holds the council and the analysis resources. Would receive the minted value.
	Actor analyzer;	// The only analyzer of the council. Signs the result reports.

	public NegativeAnalysisReward() : base("Negative Analysis Reward Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		owner		= CreateActor(topUp: true);
		analyzer	= CreateActor(topUp: true);

		AcquireDomainWithDomainName(owner, domain, 1);

		// One analyzer, so a report pays the whole reward.
		var council = new Consil { Analyzers = [analyzer.User.Key] };

		NetExec(owner.Os, [new Uccs.Rdn.ResourceCreation(new Ura(domain, Council), new ResourceData(Meaning.Ampp_Council, council), false)], owner.User.Name);
	}

	public override void Logic()
	{
		// 1. Negative reward, larger than everything the analyzer has.
		User a = FindUser(analyzer.User.Name);

		TransactionApe creation = CreateAnalysis(NegativeRequest, -(a.Energy + Excess), -(a.Spacetime + Excess));

		if(creation.Status == TransactionStatus.Confirmed)
		{
			(User ownerBefore, User analyzerBefore) = Users();

			TransactionApe report = Report(NegativeRequest);
			(User ownerAfter, User analyzerAfter) = Users();

			Assert(report.Status != TransactionStatus.Confirmed,
				   $"An analysis result with a negative reward was confirmed. " +
				   $"Domain owner: energy {ownerBefore.Energy} -> {ownerAfter.Energy}, spacetime {ownerBefore.Spacetime} -> {ownerAfter.Spacetime}. " +
				   $"Analyzer: energy {analyzerBefore.Energy} -> {analyzerAfter.Energy}, spacetime {analyzerBefore.Spacetime} -> {analyzerAfter.Spacetime}.");

			Assert(ownerAfter.Energy == ownerBefore.Energy, $"Domain owner's energy changed from {ownerBefore.Energy} to {ownerAfter.Energy} after a failed result report.");
			Assert(ownerAfter.Spacetime == ownerBefore.Spacetime, $"Domain owner's spacetime changed from {ownerBefore.Spacetime} to {ownerAfter.Spacetime} after a failed result report.");
			Assert(analyzerAfter.Energy >= 0, $"Analyzer's energy is negative: {analyzerAfter.Energy}.");
			Assert(analyzerAfter.Spacetime >= 0, $"Analyzer's spacetime is negative: {analyzerAfter.Spacetime}.");
		}
		else
			Flow.Log?.Report(this, "An analysis with a negative reward was rejected when stored.");

		// 2. Positive reward: the value moves from the domain owner to the analyzer, it is not created.
		creation = CreateAnalysis(PositiveRequest, Reward, Reward);

		Assert(creation.Status == TransactionStatus.Confirmed, $"An analysis with a positive reward was not stored: {creation.Status} {creation.Error}.");

		{
			(User ownerBefore, User analyzerBefore) = Users();

			TransactionApe report = Report(PositiveRequest);
			(User ownerAfter, User analyzerAfter) = Users();

			Assert(report.Status == TransactionStatus.Confirmed, $"An analysis result with a positive reward was not confirmed: {report.Status} {report.Error}.");

			Assert(ownerBefore.Energy - ownerAfter.Energy == Reward, $"Domain owner paid {ownerBefore.Energy - ownerAfter.Energy} energy, expected {Reward}.");
			Assert(ownerBefore.Spacetime - ownerAfter.Spacetime == Reward, $"Domain owner paid {ownerBefore.Spacetime - ownerAfter.Spacetime} spacetime, expected {Reward}.");

			Assert(analyzerAfter.Energy > analyzerBefore.Energy, $"Analyzer got no energy reward: {analyzerBefore.Energy} -> {analyzerAfter.Energy}.");
			Assert(analyzerAfter.Spacetime > analyzerBefore.Spacetime, $"Analyzer got no spacetime reward: {analyzerBefore.Spacetime} -> {analyzerAfter.Spacetime}.");

			Assert(ownerAfter.Energy + analyzerAfter.Energy <= ownerBefore.Energy + analyzerBefore.Energy,
				   $"Energy was created: the two balances went from {ownerBefore.Energy + analyzerBefore.Energy} to {ownerAfter.Energy + analyzerAfter.Energy}.");
			Assert(ownerAfter.Spacetime + analyzerAfter.Spacetime <= ownerBefore.Spacetime + analyzerBefore.Spacetime,
				   $"Spacetime was created: the two balances went from {ownerBefore.Spacetime + analyzerBefore.Spacetime} to {ownerAfter.Spacetime + analyzerAfter.Spacetime}.");
		}
	}

	/// <summary> The domain owner stores an analysis resource with the given rewards. Returns the settled transaction, confirmed or failed. </summary>
	TransactionApe CreateAnalysis(string resource, long energyReward, long spacetimeReward)
	{
		var analysis = new Analysis
						{
							Release			= GetZeroUrn(),
							Consil			= FindResource(new Ura(domain, Council)).Id,
							EnergyReward	= energyReward,
							SpacetimeReward	= spacetimeReward,
							Results			= []
						};

		TransactionApe t = TransactUntilSettled(owner.Os, [new Uccs.Rdn.ResourceCreation(new Ura(domain, resource), new ResourceData(Meaning.Ampp_Analysis, analysis), false)], owner.User.Name);

		Flow.Log?.Report(this, $"Analysis '{resource}' with rewards {energyReward} / {spacetimeReward}: {t.Status} {t.Error}");

		return t;
	}

	/// <summary> The analyzer reports a result for the analysis resource. Returns the settled transaction, confirmed or failed. </summary>
	TransactionApe Report(string resource)
	{
		var report = new AnalysisResultUpdation { Analysis = FindResource(new Ura(domain, resource)).Id, Result = AnalysisResult.Positive };

		TransactionApe t = TransactUntilSettled(analyzer.Os, [report], analyzer.User.Name);

		Flow.Log?.Report(this, $"Result report for '{resource}': {t.Status} {t.Error}");

		return t;
	}

	(User owner, User analyzer) Users() => (FindUser(owner.User.Name), FindUser(analyzer.User.Name));
}
