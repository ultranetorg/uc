using System.Text;

namespace Uccs.Fair;

public class Option : IBinarySerializable
{
	public string				Title { get; set; }
	public VotableOperation	    Operation { get; set; }

	public Option()
	{
	}

	public Option(VotableOperation operation, string text = "")
	{
		Operation = operation;
		Title = text;
	}

	public virtual void Write(Writer writer)
	{
 		writer.WriteUtf8(Title);
		writer.WriteVirtual(Operation);
	}

	public virtual void Read(Reader reader)
	{
 		Title		= reader.ReadUtf8();
		Operation	= reader.ReadVirtual<Operation>() as VotableOperation;
	}
}

public class ProposalCreation : FairOperation
{
	public AutoId				Store { get; set; }
	public AutoId				By { get; set; } /// Account Id for Moderators, Author Id for Author
	public Role					As { get; set; }
	public string				Title { get; set; }
	public string				Text { get; set; }
	public Option[]				Options { get; set; }

	public override string		Explanation => $"Store={Store}, By={By}, As={As}, Options={{{Options.First().Operation.ToString()}{(Options.Length > 1 ? $", ..." : null)}}}, Text={Text}";

	public ProposalCreation()
	{
	}

	public ProposalCreation(AutoId store, AutoId creator, Role creatorrole, VotableOperation operation, string title = "", string text = "")
	{
		Store = store;
		By = creator;
		As = creatorrole;
		Options = [new Option(operation)];
		Title = title;
		Text = text;
	}

	public ProposalCreation(AutoId store, AutoId creator, Role creatorrole, Option[] options, string title = "", string text = "")
	{
		Store = store;
		By = creator;
		As = creatorrole;
		Options = options;
		Title = title;
		Text = text;
	}
	
	public override bool IsValid(McvNet net)
	{
		var e = Store != null &&
				By != null &&
				As != Role.None &&
				Enum.IsDefined<Role>(As) &&
				(Title == null || Title.Length <= Fair.TitleLengthMaximum) &&
				(Text == null || Text.Length <= Fair.PostLengthMaximum) &&
				Options.Length > 0 &&
				Options.All(i => i.Operation.GetType() == Options[0].Operation.GetType() && i.Operation.IsValid(net) && (i.Title == null || i.Title.Length <= Fair.TitleLengthMaximum));

		return e;
	}

	public override void Read(Reader reader)
	{
		Store		= reader.Read<AutoId>();
		By			= reader.Read<AutoId>();
		As			= reader.Read<Role>();
		Title		= reader.ReadUtf8();
 		Text		= reader.ReadUtf8();
		Options		= reader.ReadArray<Option>();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Store);
		writer.Write(By);
		writer.Write(As);
		writer.WriteUtf8(Title);
 		writer.WriteUtf8(Text);
		writer.Write(Options);
	}

	public override void Execute(FairExecution execution)
	{
        if(!StoreExists(execution, Store, out var s, ref Error))
            return;

		foreach(var i in Options)
		{
			i.Operation.Store = s;
			i.Operation.User = User;
		}

 		if(!Options.All(i => i.Operation.ValidateProposal(execution, ref Error)))
 			return;
 
        var c = (FairOperationClass)execution.Mcv.Net.Constructor.TypeToCode(Options[0].Operation.GetType());

		var p = s.Policies.First(i => i.OperationClass == c);
 		///if(p == null)
 		///	throw new IntegrityException();
 
 		if(s.Proposals.Any(i =>  {
									var d = execution.Proposals.Find(i);

									if(d.OptionClass != c)
										return false;

									foreach(var a in d.Options)
										foreach(var b in Options)
											if(a.Operation.Overlaps(b.Operation))
												return true;

									return false;
								}))
 		{
 			Error = AlreadyExists;
 			return;
 		}
		
		s = execution.Stores.Affect(s.Id);

		if(As == Role.Publisher && p.Creators.HasFlag(Role.Publisher))
 		{
			if(!CanAccessAuthor(execution, By, out var a, ref Error))
				return;

			if(!IsPublisher(execution, s, By, out var x, ref Error))
				return;

			if(x.BannedTill > execution.Time)
			{
				Error = Denied;
				return;
			}

			a = execution.Authors.Affect(By);
			execution.DecreaseEnergyRating(a);
 		}
		else if(As == Role.Moderator && p.Creators.HasFlag(Role.Moderator))
 		{
			if(!CanAccessUser(execution, By, out _, ref Error))
				return;
			
			if(!IsModerator(execution, s, By, out var m, ref Error))
				return;

			if(m.BannedTill > execution.Time)
			{
				Error = Denied;
				return;
			}

			execution.DecreaseEnergyRating(s);
 		}
 		else if(As == Role.Candidate && p.Creators.HasFlag(Role.Candidate))
 		{
			CanAccessAuthor(execution, By, out var _, ref Error); if(Error != null) return;

			var a = execution.Authors.Affect(By);

			if(s.CandidacyFee.Length > 0 && s.CandidacyFee.All(i => i.Amount > 0))
				execution.TransaferAsset(s.CandidacyFee, a, s, ref Error);	if(Error != null) return;

			execution.DecreaseEnergyRating(a);
 		}
		else if(As == Role.User && p.Creators.HasFlag(Role.User))
		{
			if(!CanAccessUser(execution, By, out var _, ref Error))
				return;
		
			execution.DecreaseEnergyRating(s);
		}
		else
		{
			Error = Denied;
			return;
		}

		string _e = null;

		if(Options.Length == 1 &&  (p.Approval == ApprovalRequirement.AnyModerator	&& IsModerator(execution, Store, out _, ref _e) ||
									s.IsDiscussion(c)								&& IsModerator(execution, Store, out _, ref _e) && s.Moderators.Length == 1 ||
									s.IsReferendum(c)								&& IsPublisher(execution, s, By, out _, ref _e) && s.Publishers.Length == 1))
		{
			Options[0].Operation.Store	= s;
			Options[0].Operation.As		= As;
			Options[0].Operation.By		= As == Role.User ? User.Id : By;

			Options[0].Operation.Execute(execution);
		}
		else
		{
 			var z = execution.Proposals.Create(s);
 
 			z.Store			= Store;
			z.By			= As == Role.User ? User.Id : By;
			z.As			= As;
			z.Title			= Title;
			z.Text			= Text;
			z.Neither		= [];
			z.Any			= [];
			z.Ban			= [];
			z.Banish		= [];
 			z.Options		= Options.Select(i => new ProposalOption(i)).ToArray();
 			z.CreationTime	= execution.Time;
  
			s.Proposals = [..s.Proposals, z.Id];

			var l = execution.Net.EntityLength + (Text == null ? 0 : Encoding.UTF8.GetByteCount(Text)) + Options.Where(i => i.Title != null).Sum(i => Encoding.UTF8.GetByteCount(i.Title));

			if(As == Role.Moderator || As == Role.User)
 			{
 				execution.Allocate(s, s, l, ref Error);		if(Error != null) return;
 			}
			else if(As == Role.Publisher)
 			{
				var a = execution.Authors.Affect(By);
 				execution.Allocate(s, a, l, ref Error);
 			}
			else if(As == Role.Candidate)
 			{
				var a = execution.Authors.Affect(By);
 				execution.Allocate(a, a, l, ref Error);		if(Error != null) return;
 			}
		}

		foreach(var i in s.Proposals.Select(i => execution.Proposals.Find(i)).Where(i => {
																							var oc = (FairOperationClass)execution.Mcv.Net.Constructor.TypeToCode(i.Options[0].Operation.GetType());
																							
																							return	s.Policies.First(i => i.OperationClass == oc).Approval == ApprovalRequirement.PublishersMajority && 
																									!Uccs.Fair.Store.Restrictions.First(i => i.OperationClass == oc).Flags.HasFlag(PolicyFlag.Infinite) && 
																									execution.Time - i.CreationTime > Time.FromDays(30);
																						}))
		{
			execution.Proposals.Delete(s, i);
		}
	}
}