namespace Uccs.Net;

public class FriendAttachment : Operation, IOutworldOperation
{
	public string				Name  { get; set; }
	public Snq					Client  { get; set; }
	public Endpoint[]			Peers { get; set; }

	public override string		Explanation => $"Name={Name}, Client={Client}, Peers={{{Peers.Length}}}";
	
	public FriendAttachment()
	{
	}
		
	public override bool IsValid(McvNet net)
	{ 
		if(!Friend.Valid(Name))
			return false;

		return true;
	}

	public override void Read(Reader reader)
	{
		Name	= reader.ReadASCII();
		Client	= reader.Read<Snq>();
		Peers	= reader.ReadArray<Endpoint>();
	}

	public override void Write(Writer writer)
	{
		writer.WriteASCII(Name);
		writer.Write(Client);
		writer.Write(Peers);
	}

	public override void Execute(Execution execution)
	{
		if(execution.Friends.Find(new StringId(Name)) != null)
		{
			Error = AlreadyExists;
			return;
		}

		execution.AffectOutworlds();
		execution.OutworldTransactions.Add(	new OutworldTransaction
											{
												Id			= ++User.LastOutworld,
												User		= User.Id, 
												//Generator	= Transaction.Vote.Member,  
												Operation	= this,
												Expiration	= execution.Time + execution.Net.OutworldVerificationDurationLimit
											});

	
		execution.DecreaseEnergyRating(User);
	}

	public void SuccessExecute(Execution execution, OutworldTransaction task)
	{
		if(execution.Friends.Find(new StringId(Name)) != null) /// too late
			return;

		var s = execution.Friends.Create(Name);

		s.Peers					= Peers;
		s.Client				= Client;
		s.OutStatus				= IccTransferStatus.None;
		s.LastIncomingTransfer	= new() {Hash = execution.Net.Cryptography.ZeroHash, Results = []};
		s.LastOutgoingTransfer	= new() {Transactions = []};
		s.Balances				= [];
	}
}
