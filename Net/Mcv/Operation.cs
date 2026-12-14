using System.Numerics;
using System.Text.RegularExpressions;

namespace Uccs.Net;

public struct Portion
{
	public Unit	Factor;
	public Unit	Amount;
}

public enum OperationClass : uint
{
	None = 0, 
	Genesis						= 000_000_001, 
	UtilityTransfer				,
	CandidacyDeclaration		,
	
	User						= 001_000_000,
		UserCreation			, 
		UserKeyChange			, 
		UserPermissionAddition	, 
		UserPermissionRemoval	, 
		UserNameChange			, 
		UserBandwidthAllocation	,

	Asset						= 002_000_000, 
		AssetCreation,
		MoneyEmission,

	Relatum						= 003_000_000, 
		RelatumAttachment		,
}


public abstract class Operation : ITypeCode, IBinarySerializable
{
	public string				Error;
	public Transaction			Transaction;
	public User					User;
	public abstract string		Explanation { get; }
	public OperationId			Id;

	public const string			AlreadyExists = "Already exists";
	public const string			AlreadySet = "Already set";
	public const string			AlreadyTaken = "Already taken";
	public const string			AtLeastOneOwnerRequired = "At least one owner required";
	public const string			Denied = "Access denied";
	public const string			ExistingUserRequired = "Existing account required";
	public const string			Expired = "Expired";
	public const string			InvalidSignature = "Invalid signature";
	public const string			InvalidName = "Invalid name";
	public const string			InvalidVersion = "Invalid version";
	public const string			InvalidField = "Invalid field";
	public const string			LimitExceeded = "Limit exceeded";
	public const string			OutOfBounds = "Out of bounds";
	public const string			Mismatch = "Mismatch";
	public const string			NotAllowedForNewUser = "Not allowed for a new user";
	public const string			NotAvailable = "Not available";
	public const string			NotSatisfy = "Does Not Satisfy";
	public const string			NotFound = "Not found";
	public const string			NotSequential = "Not sequential";
	public const string			NotEnergyHolder = "Not energy holder";
	public const string			NotEnoughSpacetime = "Not enough spacetime";
	public const string			NotEnoughAsset = "Not enough asset amount";
	public const string			NotSpacetimeHolder = "Not spacetime holder";
	public const string			NotAssetHolder = "Not asset holder";
	public const string			NothingLastCreated = "Nothing last created";
	public const string			NothingToDo = "Nothing to do";
	public const string			NotReady = "Not ready";
	public const string			PublicationsExist = "Existing publications must be removed first";
	public const string			Rejected = "Rejected";
	public const string			TooLongDuration = "Too long duration";
	
	public abstract bool		IsValid(McvNet net);
	public abstract void		Execute(Execution execution);
	public abstract void		Write(Writer w);
	public abstract void		Read(Reader r);

	public Operation()
	{
	}
	 
	public override string ToString()
	{
		return $"{GetType().Name}{(Explanation == null ? null : ", Explanation=" + Explanation)}{(Error == null ? null : ", Error=" + Error)}";
	}


	public bool IsRentTimeValid(byte years)
	{
		return years is >= Mcv.EntityRentYearsMin and <= Mcv.EntityRentYearsMax;
	}

	public bool UserExists(Execution executions, AutoId id, out User account, ref string error)
	{
		account = executions.FindUser(id);

		if(account == null || account.Deleted)
		{
			error = NotFound;
			return false;
		}

		return true;
	}

	public bool CanAccessUser(Execution executions, AutoId id, out User account, ref string error)
	{
		if(!UserExists(executions, id, out account, ref error))
			return false;

		if(account.Key != User.Key)
		{
			error = Denied;
			return false;
		}

		return true;
	}

	public bool CanAccessAsset(Execution execution, string name, out Asset asset, ref string error)
	{
		if(!User.IsPermitted(execution, GetType(), User.Id))
		{
			Error = Denied;
			asset = null;
			return false;
		}

		asset = execution.Assets.Find(new StringId(name));

		if(asset == null)
		{
			Error = NotFound;
			return false;
		}
	
		return true;
	}
}
