using System;
using System.Collections.Generic;

using Uccs;
using Uccs.Net;
using Uccs.Rdn;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// An analysis with a negative reward must not create spacetime or take it from the analyzer (security review E1). <br/>
/// `AnalysisResultUpdation` adds the reward to the signer (an analyzer) and subtracts it from the owner of the
/// analysis resource's domain. With a negative reward the payment is reversed: the analyzer pays the domain owner. <br/>
/// - Negative reward, more than the analyzer has: the analysis or the result report is rejected, and no balance changes. <br/>
/// - Negative reward, within the analyzer's balance: the same. A balance check alone does not stop this one. <br/>
/// - Positive reward: spacetime moves from the domain owner to the analyzer, and none is created. <br/>
/// All cases run; failures are reported together.
/// </summary>
[TestType(TestType.Generic)]
class NegativeAnalysisReward : RdnTest
{
	const long Excess = 1_000_000_000;	// How far below zero the larger negative reward would push the analyzer.
	const long Reward = 1_000;			// A normal reward, within the balance of both users.

	const string Council			= "consil";

	readonly string domain = GetUnusedLongDomainName();

	Actor owner;	// Owns the domain that holds the council and the analysis resources. Would receive a negative reward.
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
		List<string> failures = [];

		foreach(var (name, test) in new (string, Action)[]
									{
										("Negative, more than the balance",		() => NegativeReward("negative-large", -(GetBalance(analyzer.User.Name) + Excess))),
										("Negative, within the balance",		() => NegativeReward("negative-small", -Reward)),
										("Positive",							PositiveReward)
									})
		{
			try
			{
				test();
			}
			catch(Exception ex) when(ex is not OperationCanceledException)
			{
				failures.Add($"{name}: {ex.Message}");
			}
		}

		Assert(failures.Count == 0, string.Join(Environment.NewLine, failures));
	}

	/// <summary> Either the analysis cannot be stored, or the report on it fails. No balance may change because of the report. </summary>
	void NegativeReward(string resource, long reward)
	{
		TransactionApe creation = CreateAnalysis(resource, reward);

		if(creation.Status != TransactionStatus.Confirmed)
			return;

		(long ownerBefore, long analyzerBefore) = Balances();
		TransactionApe report = Report(resource);
		(long ownerAfter, long analyzerAfter) = Balances();

		Assert(report.Status != TransactionStatus.Confirmed && ownerAfter == ownerBefore && analyzerAfter == analyzerBefore,
			   $"The result report for a reward of {reward} spacetime ended as {report.Status}. " +
			   $"Domain owner: {ownerBefore} -> {ownerAfter}. Analyzer: {analyzerBefore} -> {analyzerAfter}.");
	}

	/// <summary> The reward moves from the domain owner to the analyzer, it is not created. </summary>
	void PositiveReward()
	{
		TransactionApe creation = CreateAnalysis("positive", Reward);
		Assert(creation.Status == TransactionStatus.Confirmed, $"An analysis with a positive reward was not stored: {creation.Status} {creation.Error}.");

		(long ownerBefore, long analyzerBefore) = Balances();
		TransactionApe report = Report("positive");
		(long ownerAfter, long analyzerAfter) = Balances();

		Assert(report.Status == TransactionStatus.Confirmed, $"An analysis result with a positive reward was not confirmed: {report.Status} {report.Error}.");
		Assert(ownerBefore - ownerAfter == Reward, $"Domain owner paid {ownerBefore - ownerAfter} spacetime, expected {Reward}.");
		Assert(analyzerAfter - analyzerBefore == Reward, $"Analyzer got {analyzerAfter - analyzerBefore} spacetime, expected {Reward}.");
	}

	/// <summary> The domain owner stores an analysis resource with the given spacetime reward. Returns the settled transaction, confirmed or failed. </summary>
	TransactionApe CreateAnalysis(string resource, long reward)
	{
		var analysis = new Analysis
						{
							Release	= GetZeroUrn(),
							Consil	= FindResource(new Ura(domain, Council)).Id,
							Reward	= new AssetAmount(Asset.Spacetime, reward),
							Results	= []
						};

		TransactionApe t = TransactUntilSettled(owner.Os, [new Uccs.Rdn.ResourceCreation(new Ura(domain, resource), new ResourceData(Meaning.Ampp_Analysis, analysis), false)], owner.User.Name);

		Flow.Log?.Report(this, $"Analysis '{resource}' with a reward of {reward}: {t.Status} {t.Error}");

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

	(long owner, long analyzer) Balances() => (GetBalance(owner.User.Name), GetBalance(analyzer.User.Name));
}
