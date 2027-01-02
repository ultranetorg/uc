using System.Collections.Immutable;

namespace Uccs.Fair;

public enum ApprovalRequirement : byte
{
	None, AnyModerator, ModeratorsMajority, AllModerators, PublishersMajority
}

[Flags]
public enum Role : byte
{
	None, 
	Moderator	= 0b0001, /// User.Id
	Candidate	= 0b0010, /// Author.Id
	Publisher	= 0b0100, /// Author.Id
	User		= 0b1000, /// User.Id
}

public class Moderator : IBinarySerializable
{
	public AutoId		User { get; set; }
	public Time			BannedTill { get; set; }

	public void Read(Reader reader)
	{
		User		= reader.Read<AutoId>();
		BannedTill	= reader.Read<Time>();
	}

	public void Write(Writer writer)
	{
		writer.Write(User);
		writer.Write(BannedTill);
	}
}

public class Publisher : IBinarySerializable
{
	public AutoId			Author { get; set; }
	public Time				BannedTill { get; set; }
	public AssetAmount[]	PaymentLimits { get; set; }
	public long				SpacetimeLimit { get; set; }

	public const long		Unlimit = long.MaxValue;

	public void Read(Reader reader)
	{
		Author			= reader.Read<AutoId>();
		BannedTill		= reader.Read<Time>();
		PaymentLimits	= reader.ReadArray<AssetAmount>();
		SpacetimeLimit	= reader.Read7BitEncodedInt64();
	}

	public void Write(Writer writer)
	{
		writer.Write(Author);
		writer.Write(BannedTill);
		writer.Write(PaymentLimits);
		writer.Write7BitEncodedInt64(SpacetimeLimit);
	}

	public Publisher Clone()
	{
		return new Publisher {Author = Author, PaymentLimits = PaymentLimits, SpacetimeLimit = SpacetimeLimit, BannedTill = BannedTill};
	}
}


public enum PolicyFlag : byte
{
	None, 
	VariableCreators	= 0b0000_0001,
	VariableApproval	= 0b0000_0010,
	Infinite			= 0b0000_0100,
	Options				= 0b0000_1000,
}

public class Policy : IBinarySerializable
{
	public FairOperationClass	OperationClass { get ; set; }
	public Role					Creators { get ; set; }
	public ApprovalRequirement	Approval { get ; set; }

	public Policy()
	{
	}

	public Policy(FairOperationClass operation, Role creators, ApprovalRequirement approval)
	{
		OperationClass = operation;
		Creators = creators;
		Approval = approval;
	}

	public void Read(Reader reader)
	{
		OperationClass	= reader.Read<FairOperationClass>();
		Creators	= reader.Read<Role>();
		Approval	= reader.Read<ApprovalRequirement>();
	}

	public void Write(Writer writer)
	{
		writer.Write(OperationClass);
		writer.Write(Creators);
		writer.Write(Approval);
	}
}

public class Restiction
{
	public FairOperationClass	OperationClass { get ; set; }
	public Role					Creators { get ; set; }
	public PolicyFlag			Flags { get ; set; }

	public Restiction()
	{
	}

	public Restiction(FairOperationClass operation, Role creators, PolicyFlag flags)
	{
		OperationClass = operation;
		Creators = creators;
		Flags = flags;
	}
}

public class Store : ITableEntry<AutoId>, IBinarySerializable, IEnergyHolder, ISpacetimeHolder, ISpaceConsumer, IAssetHolder
{
	public AutoId						Id { get; set; }
	public string						Name { get; set; }
	public string						Title { get; set; }
	public string						Slogan { get; set; }
	public string						Description { get; set; }
	public AssetAmount[]				ModerationFee { get; set; }
	public AssetAmount[]				CandidacyFee { get; set; }
	public AutoId						Avatar  { get; set; }

	public Policy[]						Policies { get; set; }

	public short						Expiration { get; set; }
	public long							Space { get; set; }
	public long							Spacetime { get; set; }
	public bool							Free { get; set; }
	public AssetAmount[]				Assets { get; set; }

	public ImmutableList<Publisher>		Publishers { get; set; }
	public ImmutableList<Moderator>		Moderators { get; set; }
	public ImmutableList<AutoId>		Categories { get; set; }
	public ImmutableList<AutoId>		Proposals { get; set; }
	public ImmutableList<Survey>		Surveys { get; set; }
	public ImmutableList<AutoId>		UnpublishedPublications { get; set; }
	public ImmutableList<AutoId>		ChangedPublications { get; set; }
	public ImmutableList<AutoId>		Files { get; set; }
	public ImmutableList<AutoId>		Users { get; set; }

	public int							EnergyRating { get; set; }
	public int							EnergyRatingDay { get; set; }
	
	public int							PublicationsCount { get; set; }

	public bool							Deleted { get; set; }

	FairMcv								Mcv;

	public static readonly Restiction[]	Restrictions;
	public static readonly Policy[]		DefaultPolicies;

	public Survey						FindApprovalPolicyChangeSurvey(FairOperationClass operation) => Surveys.Find(i => i.Options[0].Operation is StoreApprovalPolicyChange o && o.Operation == operation);
//	public sbyte						FindSurveyIndex(FairOperationClass operation) => (sbyte)Surveys.FindIndex(i => i.Options[0].Operation is StoreApprovalPolicyChange o && o.Operation == operation);

	static Store()
	{
		var p = Role.Publisher;
		var m = Role.Moderator;
		var u = Role.User;
		var c = Role.Candidate;

		var vc = PolicyFlag.VariableCreators;
		var va = PolicyFlag.VariableApproval;
		var o = PolicyFlag.Options;
		var i = PolicyFlag.Infinite;
		
		Restrictions = [new (FairOperationClass.StoreModeratorAddition,	m|p,	vc	 |o),	
						new (FairOperationClass.StoreModeratorRemoval,	m|p,	vc	   |i),
						new (FairOperationClass.StoreRenaming,			m|p,	vc|va|o),
						new (FairOperationClass.StoreInfoUpdation,		m|p, 	vc|va|o),
						new (FairOperationClass.StoreAvatarChange,		m|p, 	vc|va|o),
						new (FairOperationClass.StoreAuthorsRemoval,	m|p,	vc|va|o),
						new (FairOperationClass.StoreModerationReward,	m|p,	vc|va|o),
																																								 
						new (FairOperationClass.CategoryCreation,		m|p, 	vc|va),
						new (FairOperationClass.CategoryDeletion,		m|p, 	vc|va),
						new (FairOperationClass.CategoryTypeChange,		m|p,	vc|va),
						new (FairOperationClass.CategoryMovement,		m|p,    vc|va),
						new (FairOperationClass.CategoryAvatarChange,	m|p, 	vc|va|o),
																																								 
						new (FairOperationClass.PublicationCreation,	m|p|c,	vc|va),
						new (FairOperationClass.PublicationDeletion,	m|p,	   va),
						new (FairOperationClass.PublicationUpdation,	m, 		   va),
						new (FairOperationClass.PublicationPublish,		m, 		   va),
						new (FairOperationClass.PublicationUnpublish,	m, 		   va),
																																 
						new (FairOperationClass.UserRegistration,		u, 		   va),
						new (FairOperationClass.UserUnregistration,		m, 		   va),
																									  							 
						new (FairOperationClass.ReviewCreation,			u, 		   va),
						new (FairOperationClass.ReviewEdit,				u, 		   va),
						new (FairOperationClass.ReviewDeletion,			u|m,	   va)];

		DefaultPolicies =  [new (FairOperationClass.StoreModeratorAddition,	Role.Moderator|Role.Publisher,					ApprovalRequirement.PublishersMajority),	
							//new (FairOperationClass.StoreModeratorRemoval,	Role.Moderator|Role.Publisher,				ApprovalRequirement.PublishersMajority),
							new (FairOperationClass.StoreRenaming,			Role.Moderator|Role.Publisher,					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.StoreInfoUpdation,		Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.StoreAvatarChange,		Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.StoreAuthorsRemoval,	Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.StoreModerationReward,	Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
																																							
							new (FairOperationClass.CategoryCreation,		Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.CategoryDeletion,		Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.CategoryMovement,		Role.Moderator|Role.Publisher,					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.CategoryTypeChange,		Role.Moderator|Role.Publisher,					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.CategoryAvatarChange,	Role.Moderator|Role.Publisher, 					ApprovalRequirement.AnyModerator),
																																							
							new (FairOperationClass.PublicationCreation,	Role.Moderator|Role.Publisher|Role.Candidate, 	ApprovalRequirement.AnyModerator),
							new (FairOperationClass.PublicationDeletion,	Role.Moderator|Role.Publisher,					ApprovalRequirement.AnyModerator),
							new (FairOperationClass.PublicationUpdation,	Role.Moderator, 								ApprovalRequirement.AnyModerator),
							new (FairOperationClass.PublicationPublish,		Role.Moderator, 								ApprovalRequirement.AnyModerator),
							new (FairOperationClass.PublicationUnpublish,	Role.Moderator, 								ApprovalRequirement.AnyModerator),
																																							
							new (FairOperationClass.UserRegistration,		Role.User, 										ApprovalRequirement.AnyModerator),
							new (FairOperationClass.UserUnregistration,		Role.Moderator, 								ApprovalRequirement.AnyModerator),
																																							
							new (FairOperationClass.ReviewCreation,			Role.User, 										ApprovalRequirement.AnyModerator),
							new (FairOperationClass.ReviewEdit,				Role.User, 										ApprovalRequirement.AnyModerator),
							new (FairOperationClass.ReviewDeletion,			Role.User|Role.Moderator, 						ApprovalRequirement.AnyModerator)];
	}																									

	public Store()
	{
	}

	public Store(FairMcv mcv)
	{
		Mcv = mcv;
	}

	public override string ToString()
	{
		return $"{Id}, {Title}";
	}

	public object Clone()
	{
		var a = new Store(Mcv)  
				{
					Id						= Id,
					Name					= Name,
					Title					= Title,
					Slogan					= Slogan,
					Description				= Description,
					ModerationFee			= ModerationFee,
					CandidacyFee			= CandidacyFee,
					Avatar					= Avatar,
					
					Policies				= Policies,

					Expiration				= Expiration,
					Space					= Space,
					Spacetime				= Spacetime,
					Free					= Free,
					Assets				= Assets,

					Publishers				= Publishers,
					Moderators				= Moderators,
					Categories				= Categories,
					Surveys					= Surveys,
					Proposals				= Proposals,
					UnpublishedPublications	= UnpublishedPublications,
					ChangedPublications		= ChangedPublications,
					Files					= Files,
					Users					= Users,

					PublicationsCount		= PublicationsCount,
				};
		
		(this as IEnergyHolder).Copy(a);
		(this as ISpacetimeHolder).Copy(a);
		(this as ISpaceConsumer).Copy(a);
		(this as IAssetHolder).Copy(a);

		return a;
	}

	public bool IsPermitted(Execution executions, Type operation, AutoId signer)
	{
		return  false; /// Moderators[0] == signer;
	}

	public void ReadMain(Reader reader)
	{
		Read(reader);
	}

	public void WriteMain(Writer writer)
	{
		Write(writer);
	}

	public void Cleanup(Round lastInCommit)
	{
	}

	public void Read(Reader reader)
	{
		Id							= reader.Read<AutoId>();
		Name						= reader.ReadUtf8();
		Title						= reader.ReadUtf8();
		Slogan						= reader.ReadUtf8();
		Description					= reader.ReadUtf8();
		ModerationFee				= reader.ReadArray<AssetAmount>();
		CandidacyFee				= reader.ReadArray<AssetAmount>();
		Avatar						= reader.ReadNullable<AutoId>();
		
		Policies					= reader.ReadArray<Policy>();
		
		Publishers					= reader.ReadImmutableList<Publisher>();
		Moderators					= reader.ReadImmutableList<Moderator>();
		Categories					= reader.ReadImmutableList<AutoId>();
		Proposals					= reader.ReadImmutableList<AutoId>();
		Surveys						= reader.ReadImmutableList<Survey>();
		UnpublishedPublications		= reader.ReadImmutableList<AutoId>();
		ChangedPublications			= reader.ReadImmutableList<AutoId>();
		Files						= reader.ReadImmutableList<AutoId>();
		Users						= reader.ReadImmutableList<AutoId>();

		PublicationsCount			= reader.Read7BitEncodedInt();

		(this as IEnergyHolder).ReadEnergyHolder(reader);
		(this as ISpacetimeHolder).ReadSpacetimeHolder(reader);
		(this as ISpaceConsumer).ReadSpaceConsumer(reader);
		(this as IAssetHolder).ReadAssetHolder(reader);
	}

	public void Write(Writer writer)
	{
		writer.Write(Id);
		writer.WriteUtf8(Name);
		writer.WriteUtf8(Title);
		writer.WriteUtf8(Slogan);
		writer.WriteUtf8(Description);
		writer.Write(ModerationFee);
		writer.Write(CandidacyFee);
		writer.WriteNullable(Avatar);
		
		writer.Write(Policies);

		writer.Write(Publishers);
		writer.Write(Moderators);
		writer.Write(Categories);
		writer.Write(Proposals);
		writer.Write(Surveys);
		writer.Write(UnpublishedPublications);
		writer.Write(ChangedPublications);
		writer.Write(Files);
		writer.Write(Users);

		writer.Write7BitEncodedInt(PublicationsCount);

		(this as IEnergyHolder).WriteEnergyHolder(writer);
		(this as ISpacetimeHolder).WriteSpacetimeHolder(writer);
		(this as ISpaceConsumer).WriteSpaceConsumer(writer);
		(this as IAssetHolder).WriteAssetHolder(writer);
	}


	//public bool IsReferendum(Proposal proposal)
	//{
	//	return Store.Find(proposal.Store).ApprovalPolicies[Enum.Parse<FairOperationClass>(proposal.Option.GetType().Name)] == ApprovalPolicy.ElectedByAuthorsMajority;
	//}

	public bool IsReferendum(FairOperationClass operation)
	{
		return Policies.First(i => i.OperationClass == operation).Approval == ApprovalRequirement.PublishersMajority;
	}

	public bool IsDiscussion(FairOperationClass operation)
	{
		var a = Policies.First(i => i.OperationClass == operation).Approval;

		return a == ApprovalRequirement.AnyModerator || a == ApprovalRequirement.ModeratorsMajority || a == ApprovalRequirement.AllModerators;
	}

}
