using System.Collections.Immutable;
using System.Text;

namespace Uccs.Fair;

public class StoreCreation : FairOperation
{
	public string				Title { get; set; }
	public byte					Years {get; set;}

	public override string		Explanation => $"{Title}, Years{Years}";

	public StoreCreation()
	{
	}

	public override bool IsValid(McvNet net)
	{
		return	IsRentTimeValid(Years) && IsTitleValid(Title);;
	}

	public override void Read(Reader reader)
	{
		Title = reader.ReadUtf8();
		Years = reader.ReadByte();
	}

	public override void Write(Writer writer)
	{
		writer.WriteUtf8(Title);
		writer.Write(Years);
	}

	public override void Execute(FairExecution execution)
	{
		if(execution.Transaction.Nonce == 0)
		{
			Error = NotAllowedForNewUser;
			return;
		}

		var s = execution.Stores.Create(User);

		s.Title			= Title;
		s.Policies		= Store.DefaultPolicies;
		s.Space			= execution.Net.EntityLength;
		s.Moderators	= [new Moderator {User = User.Id}];

		s.Surveys = s.Policies.Select(i =>	{
 												var z = new Survey();
 
												z.Id		= new AutoId(execution.IncrementMetaInt(FairMetaEntityType.SurveyIdCounter));
												z.LastWin	= (sbyte)SpecialChoice.Neither;
 												z.Options	= Enum.GetValues<ApprovalRequirement>()	.Where(i => i != ApprovalRequirement.None)
																									.Select(a => new SurveyOption(	new StoreApprovalPolicyChange
																																	{
																																		Operation = i.OperationClass, 
																																		Approval = a
																																	}))
																									.ToImmutableList();
												return z;
											}).ToImmutableList();


		User.ModeratedStores = User.ModeratedStores.Add(s.Id);

		execution.StoreTitles.Index(Title, null, s.Id);

		execution.Prolong(User, s, Time.FromYears(Years), ref Error);		if(Error != null) return;
		execution.DecreaseEnergyRating(User);
	}
}
