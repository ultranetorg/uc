using Uccs.Fair;
using Uccs.Net;

namespace TestAutomation.Tests.Fair;

/// <summary>
/// Operation spacetime fee validation tests.
/// - Site creation, 1 year.
/// - Site creation, 7 years.
/// - Site top-up.
/// - Author creation, 1 year.
/// - Author creation, 6 years.
/// - Author top-up.
/// - Product creation.
/// - Product update: setting a license type.
/// - Proposal to publish a product.
/// - Site user registration.
/// - Site category creation.
/// - File creation.
/// - File deletion.
/// - Author description, title and reference updates.
/// </summary>
[TestType(TestType.Generic)]
class FeeValidation : FairTest
{
	Actor siteCreator;

	const uint genericYearFeeSt = 100 * 365;

	Store S => McvFind<Store>(FindFairUser(siteCreator.User.Name).ModeratedStores[0]);

	public FeeValidation() : base("Fee Validation Test") { }

	public override void Init()
	{
		CreateMinimalNetwork();

		siteCreator = CreateActor(topUp: true);
	}

	public override void Logic()
	{
		// Site creation, 1 year.
		var diff = GetSpacetimeDiff(siteCreator.User, () => CreateStore(siteCreator, "Site", 1));
		AssertFee(-genericYearFeeSt, diff, "Site creation, 1 year");

		////Site creation, 7 years.
		short years = 7;
		diff = GetSpacetimeDiff(siteCreator.User, () => CreateStore(siteCreator, "Site", years));
		AssertFee(-genericYearFeeSt * years, diff, $"Site creation, {years} years");

		// Site top-up.
		uint storeTopUp = 130500230;
		long stDiff = GetStoreSpacetimeDiff(S.Id, () => TopUpStore(S.Id, storeTopUp));
		AssertFee(storeTopUp, stDiff, "Site top-up");

		// Author creation, 1 year.
		stDiff = GetSpacetimeDiff(siteCreator.User, () => CreateAuthor(siteCreator, "Author", years: 1));
		AssertFee(-genericYearFeeSt, stDiff, "Author creation, 1 year");

		AutoId authorId = FindFairUser(siteCreator.User.Name).Authors[0];

		// Author creation, 6 years.
		years = 6;
		stDiff = GetSpacetimeDiff(siteCreator.User, () => CreateAuthor(siteCreator, "Author", years));
		AssertFee(-genericYearFeeSt * years, stDiff, $"Author creation, {years} years");

		// Author top-up.
		long authorTopUp = 13050230;
		stDiff = GetAuthorSpacetimeDiff(authorId, () => TopUpAuthor(authorId, authorTopUp));
		AssertFee(authorTopUp, stDiff, "Author top-up");

		// Product creation.
		stDiff = GetAuthorSpacetimeDiff(authorId, () =>
			NetExec(siteCreator.Os, $"product c author={authorId} title=Title type={ProductType.Software} by={siteCreator.User.Name}")
		);
		AssertFee(-genericYearFeeSt, stDiff, "Product creation");

		// Setting a license type.
		stDiff = GetAuthorSpacetimeDiff(authorId, () =>
			NetExec(siteCreator.Os, $"product u id={McvFind<Author>(authorId).Products[^1]} definition={Token.LicenseType}=some_tag by={siteCreator.User.Name}")
		);
		AssertFee(-365 * 8, stDiff, "Product update"); // The new value has 8 characters -> 8 byte/days each day.
		// TODO krs One more product change.

		// Setting author title. Must come before the publication request: the title is locked once the author has publications.
		string title = "Big beautiful title";
		NetExec(siteCreator.Os, $"author info id={authorId} title=\"{title}\" by={siteCreator.User.Name}");
		Author au = McvFind<Author>(authorId);
		stDiff = GetAuthorSpacetimeDiff(authorId,
			() => NetExec(siteCreator.Os, $"author info id={authorId} title=\"{title}\" by={siteCreator.User.Name}"));
		AssertFee(-(title.Length * 365 - au.Title.Length * (365-1)), stDiff, "Author title");

		// Proposal to publish a product. PublicationCreations proposal is approved by any moderator -> is discussion -> site pays for the operation.
		stDiff = GetAuthorSpacetimeDiff(authorId, () =>
			Propose(siteCreator.Os, S.Id, authorId, new PublicationCreation { Product = McvFind<Author>(authorId).Products[0] }, siteCreator.User.Name, Uccs.Fair.Role.Candidate)
		);
		AssertFee(-genericYearFeeSt, stDiff, "Publication request, paid by the author");

		// Site user registration. AFAIK always free.
		stDiff = GetSpacetimeDiff(siteCreator.User, () =>
			Propose(siteCreator.Os, S.Id, siteCreator.User.Id, new UserRegistration(), siteCreator.User.Name, role: Uccs.Fair.Role.User)
		);
		// User registration is free!
		AssertFee(0, stDiff, "User registration");

		// Category creation.
		// Site should fund this operation, not creator of the proposal (it is a "discussion", see `ProposalVoting.cs:66:Execute()`) - verification.
		stDiff = GetStoreSpacetimeDiff(S.Id, () =>
			Propose(siteCreator.Os, S.Id, siteCreator.User.Id, new CategoryCreation { Title = "Misc" }, siteCreator.User.Name, role: Uccs.Fair.Role.Moderator)
		);
		AssertFee(-genericYearFeeSt, stDiff, "Category creation, paid by the site");
		stDiff = GetSpacetimeDiff(siteCreator.User, () =>
			Propose(siteCreator.Os, S.Id, siteCreator.User.Id, new CategoryCreation { Title = "Misc" }, siteCreator.User.Name, role: Uccs.Fair.Role.Moderator)
		);
		AssertFee(0, stDiff, "Category creation, proposal creator's balance");

		// TODO: What if last mod votes himself out?

		// File creation fee validation.
		string filePath = GetTestImagePath();
		long fileSpaceTime = GetFileSpacetimeRequirement(filePath);
		TopUpAuthor(authorId, fileSpaceTime);
		stDiff = GetAuthorSpacetimeDiff(authorId, 
			() => CreateAuthorFile(siteCreator, authorId, filePath, FairMime.ImageJpg));
		AssertFee(-fileSpaceTime, stDiff, "File creation");

		// File deletion refund validation.
		stDiff = GetAuthorSpacetimeDiff(authorId, 
			() => DestroyFile(siteCreator, McvFind<Author>(authorId).Files[^1]));
		// Subtract one day, we never refund the day of creation operation.
		AssertFee(fileSpaceTime - GetFileSpacetimeRequirement(filePath, 1), stDiff, "File deletion refund");
		
		// Setting author description.
		string desc = "Big beautiful title";
		stDiff = GetAuthorSpacetimeDiff(authorId,
			() => NetExec(siteCreator.Os, $"author info id={authorId} description=\"{desc}\" by={siteCreator.User.Name}"));
		AssertFee(-desc.Length * 365, stDiff, "Author description");

		// Setting author reference.
		string newRefText = "My stinky link";
		string newRefUri = "google.com.org.uk.abob";
		stDiff = GetAuthorSpacetimeDiff(authorId,
			() => NetExec(siteCreator.Os, $"author info id={authorId} ref={{text=\"{newRefText}\" uri={newRefUri}}} by={siteCreator.User.Name}"));
		AssertFee(-(newRefText.Length + newRefUri.Length) * 365, stDiff, "Author reference");
	}

	/// <summary> Compares a change of a spacetime balance: negative when a fee is paid, positive for a top-up or a refund. </summary>
	void AssertFee(long expected, long actual, string operation)
	{
		Assert(actual == expected, $"{operation}: the balance changed by {actual} spacetime, expected {expected}.");
	}
}

