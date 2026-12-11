using System.Text;

namespace Uccs.Fair;

public class ReviewCreation : VotableOperation
{
	public AutoId				Publication { get; set; }
	public string				Text { get; set; }
	public byte					Rating { get; set; }

	public override bool		IsValid(McvNet net) => Text.Length <= Fair.PostLengthMaximum && Rating <= 100;
	public override string		Explanation => $"Publication={Publication} Rating={Rating} Text={Text}";

	public override void Read(Reader reader)
	{
		Publication = reader.Read<AutoId>();
		Rating		= reader.ReadByte();
		Text		= reader.ReadUtf8();
	}

	public override void Write(Writer writer)
	{
		writer.Write(Publication);
		writer.Write(Rating);
		writer.WriteUtf8(Text);
	}

	public override bool Overlaps(VotableOperation other)
	{
		var o = other as ReviewCreation;

		return Publication == o.Publication && o.User.Id == User.Id;
	}
	
	public override bool ValidateProposal(FairExecution execution, ref string error)
	{
		if(!PublicationExists(execution, Publication, out var p, ref error))
			return false;

		if(!User.Stores.Contains(p.Store))
		{
			error = Denied;
			return false;
		}

		if(!p.Flags.HasFlag(PublicationFlags.ApprovedByAuthor))
		{
			error = NotApproved;
			return false;
		}

		if(p.Category == null)
		{
			error = NotPublished;
			return false;
		}

		if(User.Reviews.Any(i => execution.Reviews.Find(i).Publication == Publication))
		{
			error = AlreadyExists;
			return false;
		}

		return true;
	}

	public override void Execute(FairExecution execution)
	{
		var v = execution.Reviews.Create(Publication);

		v.Publication	= Publication;
		v.Creator		= User.Id;
		v.Rating		= Rating;
		v.Text			= Text;
		v.Created		= execution.Time;

		var p = execution.Publications.Affect(Publication);
		
		p.Reviews = p.Reviews.Insert(0, v.Id);
		p.RatingSum += Rating;
		p.RatingCount++;

		User.Reviews = User.Reviews.Add(v.Id);

		var r = execution.Products.Find(p.Product);
		var a = execution.Authors.Affect(r.Author);
		
		execution.Allocate(Store, a, execution.Net.EntityLength + Encoding.UTF8.GetByteCount(Text), ref Error);			if(Error != null) return;
		execution.RewardForModeration(Store, a, ref Error);
	}
}