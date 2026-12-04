using System.Collections;
using System.Collections.Immutable;
using System.Diagnostics;
using System.Text;

namespace Uccs.Net;

public abstract class Round : IBinarySerializable
{
	public int											Id;
	public int											Try;
	public int											TargetId	=> Id - Net.P;
	public int											VotingId	=> Id + Net.P;
	public Round										Previous	=> Mcv.FindRound(Id - 1);
	public Round										Next		=> Mcv.FindRound(Id + 1);
	public Round										Target		=> Mcv.FindRound(TargetId);
	public Round										Voting		=> Mcv.FindRound(Id + Net.P);
	public long											PerVoteOperationsMaximum		=> Mcv.Net.OperationsPerRoundMaximum / (Id < Mcv.JoinToVote ? 1 : Senders.Count());
	//public long										PerVoteTransactionsLimit		=> Mcv.Net.TransactionsPerRoundMaximum / Members.Count;
	//public long										PerVoteBandwidthAllocationLimit	=> Mcv.Net.BandwidthAllocationPerRoundMaximum / Members.Count;

	public bool											IsFull => AffectedCount >= Net.AffectedsMaximum;
	public virtual int									AffectedCount => Mcv.Tables.Sum(i => AffectedByTable(i).Count);

	public Dictionary<int, int>[]						NextEids;
	public ImmutableDictionary<MetaId, MetaEntity>		AffectedMetas = ImmutableDictionary<MetaId, MetaEntity>.Empty;
	public ImmutableDictionary<AutoId, User>			AffectedUsers = ImmutableDictionary<AutoId, User>.Empty;
	public TableState<StringId, Friend, FriendTable>	Friends;
	public long[]										Spacetimes;
	public long[]										Bandwidths;
	public List<Member>									Candidates;
	public List<OutworldTransaction>					OutworldTransactions;
	public OrderedDictionary<IccpTransaction, string>	IccTransactions;
	public List<Member>									Members;

	public Member[]										Senders;
	public Member[]										Voters;

	public List<Vote>									Votes = [];
	public List<AutoId>									Forkers = [];
	public List<Vote>									VotesOfTry = [];
	public List<Vote>									Payloads = [];
	public List<Vote>									Selected = [];

	public IEnumerable<Transaction>						OrderedTransactions => Payloads.OrderBy(i => i.Generator).SelectMany(i => i.Transactions);
	public IEnumerable<Transaction>						Transactions => Confirmed ? ConsensusTransactions : OrderedTransactions;

	public Time											ConsensusTime;
	public Transaction[]								ConsensusTransactions;
	public AutoId[]										ConsensusMemberLeavers;
	public AutoId[]										ConsensusViolators;
	public PublicKey[]									ConsensusFundJoiners = [];
	public PublicKey[]									ConsensusFundLeavers = [];
	public long											ConsensusOperationCost;
	//public int											ConsensusOverloadRound;
	public byte[][]										ConsensusIncomingTransfers;
	public IccpTransferResult[]							ConsensusOutgoingTransfers;
	public OutworldResult[]								ConsensusOutworlds = {};

	public bool											Confirmed = false;
	public byte[]										Hash;

	public List<PublicKey>								Funds;

	public Mcv											Mcv;
	public McvNet										Net => Mcv.Net;

	public byte[]										Raw { get; set; }

	public abstract long								UserAllocationFee();
	public virtual void									CopyConfirmed(){}
	public virtual void									RegisterForeign(Operation operation, Time time){}

	public int											MinimumForConsensus;

	public Round FindParent(int level)
	{
		var p = Target;

		for(int i = 0; i < level; i++)
		{
			p = p.Target;

			if(p == null)
				break;
		}

		return p;
	}

	public int MinimalFilling
	{
		get
		{
			var n = Senders.Count();

			if(n == 1)	return 1;
			if(n == 2)	return 2;
			if(n == 4)	return 3;
	
			return n * 2/3;
		}
	}


	public Round(Mcv c)
	{
		Mcv = c;
		NextEids	= Mcv.Tables.Select(i => new Dictionary<int, int>()).ToArray();
		Friends		= new (c.Friends);
	}

	public override string ToString()
	{
		return $"{nameof(Id)}={Id}, {nameof(Try)}={Try}, V/VoT/P={Votes.Count}({VotesOfTry.Count}/{Payloads.Count}, {nameof(Confirmed)}={Confirmed}, {nameof(Members)}={Members?.Count}, {nameof(ConsensusTime)}={ConsensusTime}, {nameof(Hash)}={Hash?.ToHex()}";
	}

	public void UpdateVoters()
	{
 		Voters = [..Senders.OrderByHash(i => i.Generator.Raw, [(byte)(Try>>24), (byte)(Try>>16), (byte)(Try>>8), (byte)Try, ..Mcv.FindRound(Id - Mcv.JoinToVote).Hash]).Take(Mcv.RequiredVotersMaximum)];

		MinimumForConsensus = Voters.Length switch
											{ 
												1 => 1,
												2 => 2,
												4 => 3,
												_ => Voters.Length * 2/3
											};
	}

	public void ReUpdate()
	{
		VotesOfTry.Clear();	
		Payloads.Clear();
		Selected.Clear();

		foreach(var i in Votes)
		{
			if(i.Try == Try)
	 		{	
				if(i.Generator == AutoId.God)
					i.Status = VoteStatus.OK;
				else
					Mcv.Check(i);

				if(i.Status == VoteStatus.OK)
				{	
					VotesOfTry.Add(i);
					
					if(i.Transactions.Any())
						Payloads.Add(i);

					if(Voters.Any(j => j.Generator == i.Generator))
						Selected.Add(i);
				}
			}
		}
	}

	public virtual IDictionary AffectedByTable(TableBase table)
	{
		if(table == Mcv.Users)		return AffectedUsers;
		if(table == Mcv.Metas)		return AffectedMetas;
		if(table == Mcv.Friends)	return Friends.Affected;

		throw new IntegrityException();
	}

	public virtual void ClearAffected()
	{
		AffectedMetas = ImmutableDictionary<MetaId, MetaEntity>.Empty;
		AffectedUsers = ImmutableDictionary<AutoId, User>.Empty;
		Friends.Affected.Clear();
	}

	public virtual S FindState<S>(TableBase table) where S : TableStateBase
	{
		if(table == Mcv.Friends)	return Friends as S;

		return null;
	}

	public IDictionary<K, E> AffectedByTable<K, E>(TableBase table)
	{
		return AffectedByTable(table) as IDictionary<K, E>;
	}
	
	public virtual void Elect(Vote[] votes, int gq)
	{
	}

	public byte[] Summarize()
	{
		if(Selected.Count < MinimumForConsensus)
			return null;

		var min = MinimumForConsensus;
					
		ConsensusOperationCost	= Id == 0 ? 0 : Previous.ConsensusOperationCost;
		//ConsensusOverloadRound	= Id == 0 ? 0 : Previous.ConsensusOverloadRound;

		//var tn = all.Sum(i => i.Transactions.Sum(i => i.Operations.Length));
		//var e = tn - Mcv.Net.OperationsPerRoundMaximum;
		//
		//if(e > 0)
		//{
		//	//ConsensusECEnergyCost *= Mcv.Net.OverloadFeeFactor;
		//	//ConsensusOverloadRound = Id;
		//
		//	var gi = all.AsEnumerable().GetEnumerator();
		//
		//	do
		//	{
		//		if(!gi.MoveNext())
		//			gi.Reset();
		//		
		//		if(gi.Current.Transactions.Sum(i => i.Operations.Length) > Net.ex PerVoteTransactionsLimit)
		//		{
		//			e--;
		//			gi.Current.TransactionCountExcess++;
		//		}
		//	}
		//	while(e > 0);
		//
		//	foreach(var i in all.Where(i => i.TransactionCountExcess > 0))
		//	{
		//		//var ts = new Transaction[i.Transactions.Length - i.TransactionCountExcess];
		//		//Array.Copy(i.Transactions, i.TransactionCountExcess, ts, 0, ts.Length);
		//		i.Transactions = i.Transactions[..^i.TransactionCountExcess];
		//	}
		//}
		//else 
		//{
		//	if(ConsensusECEnergyCost > 1 && Id - ConsensusOverloadRound > Mcv.P)
		//		ConsensusECEnergyCost /= Net.OverloadFeeFactor;
		//}
		
		if(Id > 0)
		{
			ConsensusTime = Previous.ConsensusTime;

			for(int n = 0; n < 8; n++) /// 8 means 256 seconds ~= 4 min maximal deviation
			{
				var g = Selected.GroupBy(i => i.Time.Seconds >> n).MaxBy(i => i.Count());

				if(g.Count() >= min)
				{	
					var t = new Time((int)(g.Sum(i => (long)i.Time.Seconds)/g.Count()));

					if(t > Previous.ConsensusTime)
					{
						ConsensusTime = t;
						break;
					}
				}
			}
		}

		var txs = Payloads.OrderBy(i => i.Generator).SelectMany(i => i.Transactions).ToArray();

		Execute(txs);

		ConsensusTransactions = [..txs.Where(i => i.OverallError == null)];

		if(Id < Net.P)
		{
			ConsensusMemberLeavers = [];
			ConsensusViolators = [];
			ConsensusIncomingTransfers = [];
			ConsensusOutgoingTransfers = [];
			Funds = [];
			//ConsensusFundJoiners = [];
			//ConsensusFundLeavers = [];
		}
		else
		{
			var svotes = Id < Mcv.JoinToVote ? [] : Selected.ToArray();

			ConsensusMemberLeavers = svotes	.SelectMany(i => i.Leavers).Distinct()
											.Where(x => Members.Any(j => j.Generator == x) && svotes.Count(b => b.Leavers.Contains(x)) >= min)
											.Order().ToArray();

			ConsensusViolators = svotes	.SelectMany(i => i.Violators).Distinct()
										.Where(x => svotes.Count(b => b.Violators.Contains(x)) >= min)
										.Order().ToArray();

			ConsensusIncomingTransfers = svotes.SelectMany(i => i.FriendTransferRequests).Distinct(Bytes.EqualityComparer)
													.Where(v => svotes.Count(i => i.FriendTransferRequests.Contains(v, Bytes.EqualityComparer)) >= min)
													.Order(Bytes.Comparer).ToArray();

			ConsensusOutgoingTransfers = svotes.SelectMany(i => i.FriendTransferConfirmations).Distinct()
														 .Where(v => svotes.Count(i => i.FriendTransferConfirmations.Contains(v)) >= min)
														 .Order().ToArray();

			ConsensusOutworlds = svotes	.SelectMany(i => i.OutworldResults)
										.Distinct()
										.Where(x => OutworldTransactions.Any(o => o.User == x.User && o.Id == x.Id) && svotes.Count(b => b.OutworldResults.Contains(x)) >= min)
										.Order().ToArray();

			Elect(svotes, min);
		}

		Hashify(); /// depends on Mcv.GraphHash 

		///Mcv.Log?.Report(this, $"Summarize {this} - Payloads={string.Join(" ", Payloads.Select(i => i.User))} - VotesOfTry={string.Join(" ", VotesOfTry.Select(i => i.User))} - Votes={string.Join(" ", Votes.Select(i => i.User))}");

		return Hash;
	}
	
	public IEnumerable<AutoId> ProposeViolators()
	{
		return Forkers;
	}

	public IEnumerable<AutoId> ProposeMemberLeavers(AutoId generator)
	{
		if(Id < Mcv.JoinToVote + Mcv.JoinToVote - 1)
			return [];

		var prevs = Enumerable.Range(TargetId - Net.P, Net.P).Select(Mcv.FindRound);

		if(prevs.Any(i => i == null)) /// if just synchronized
			return [];

		var l = Target.Senders.Where(i => !Target.VotesOfTry.Any(v => v.Generator == i.Generator) && /// did not sent a vote
										  !prevs.Any(r => r.VotesOfTry.Any(v => v.Generator == generator && v.Leavers.Contains(i.Generator)))) /// not yet proposed in prev [Pitch-1] rounds
							 .Select(i => i.Generator);
		return l;
	}

	public virtual Execution CreateExecution(Transaction transaction)
	{
		return new Execution(Mcv, this, transaction);
	}

	public virtual void FinishExecution()
	{
	}
	
	public virtual void Execute(IEnumerable<Transaction> transactions, bool examine = false)
	{
		if(Confirmed)
			throw new IntegrityException();

		if(Id != 0 && Previous == null)
			return;

		foreach(var t in transactions)
		{	
			t.Error = null;

			foreach(var o in t.Operations)
				o.Error = null;
		}

		AffectedMetas		= Id == 0 ? ImmutableDictionary<MetaId, MetaEntity>.Empty : Previous.AffectedMetas;
		AffectedUsers		= Id == 0 ? ImmutableDictionary<AutoId, User>.Empty : Previous.AffectedUsers;
		Candidates			= Id == 0 ? [] : Previous.Candidates; /// cloned in Execution.AffectCandidate
		Members				= Id == 0 ? [] : Previous.Members;
		Funds				= Id == 0 ? [] : Previous.Funds;
		Bandwidths			= Id == 0 ? [] : Previous.Bandwidths;
		Spacetimes			= Id == 0 ? [] : Previous.Spacetimes;
		OutworldTransactions= Id == 0 ? [] : Previous.OutworldTransactions;
		IccTransactions		= Id == 0 ? [] : Previous.IccTransactions;
		
		NextEids = [..Mcv.Tables.Select(i => (Dictionary<int, int>)null)];
		for(int i = 0; i < NextEids.Length; i++)
		{
			NextEids[i] = Id == 0 ? [] : new(Previous.NextEids[i]); 
		}

		foreach(var i in Mcv.Tables)
			FindState<TableStateBase>(i)?.StartRoundExecution(this);

		foreach(var t in transactions)
		{
			var e = CreateExecution(t);
			
			e.EnergySpenders	= [];
			e.SpacetimeSpenders	= [];
			e.OperationCost		= ConsensusOperationCost;

			var u = e.AffectSigner();

			if(u == null)
				continue;
			
			u.Energy -= t.Bonus;

			if(u.Energy < 0)
			{
				t.Error = Operation.NotEnoughEnergy;
				break;
			}

			foreach(var o in t.Operations)
			{
				o.User = u;

				o.Execute(e);

				if(o.Error != null)
					break;

				foreach(var i in e.EnergySpenders)
				{
					if(i.Energy < 0)
					{
						o.Error = Operation.NotEnoughEnergy;
						break;
					}
				
					if(i.EnergyNext < 0)
					{
						o.Error = Operation.NotEnoughEnergyNext;
						break;
					}
				}

				foreach(var i in e.SpacetimeSpenders)
				{
					if(i.Spacetime < 0)
					{
						o.Error = Operation.NotEnoughSpacetime;
						break;
					}
				}
			}
			
			if(t.OverallError == null && !examine)
			{
				u.LastNonce++;
	
				Absorb(e);
			}
		}

		FinishExecution();
	}

	public virtual void Absorb(Execution execution)
	{
		for(int t=0; t<Mcv.Tables.Length; t++)
			foreach(var i in execution.NextEids[t])
				NextEids[t][i.Key] = i.Value;

		AffectedMetas		= AffectedMetas.SetItems(execution.AffectedMetas);
		AffectedUsers		= AffectedUsers.SetItems(execution.AffectedUsers);
		Candidates			= execution.Candidates;
		Spacetimes			= execution.Spaces;
		Bandwidths			= execution.Bandwidths;
		OutworldTransactions	= execution.OutworldTransactions;
		IccTransactions		= execution.IccTransactions;

		Friends.Absorb(execution.Friends);
	}

	public void Confirm()
	{
 		if(Mcv.Constructed && !Monitor.IsEntered(Mcv.Lock))
 			Debugger.Break();
 
		if(Confirmed)
			throw new IntegrityException();

		if(Id > 0 && Mcv.LastConfirmedRound != null && Mcv.LastConfirmedRound.Id + 1 != Id)
			throw new IntegrityException("LastConfirmedRound.Id + 1 == Id");

		Execute(ConsensusTransactions);

		OutworldTransactions	= [..OutworldTransactions];
		IccTransactions		= new(IccTransactions);

		CopyConfirmed();
		
		foreach(var (i, t) in ConsensusTransactions.Index())
		{
			t.Id = new (Id, i);
			
			foreach(var (j, o) in t.Operations.Index())
			{	
				o.Id = new (Id, i, j);
				RegisterForeign(o, ConsensusTime);
			}
		}

		var e = CreateExecution(null);

		ConfirmForeign(e);

		foreach(var t in OrderedTransactions)	t.Status = TransactionStatus.FailedOrNotFound;
		foreach(var t in ConsensusTransactions)	t.Status = TransactionStatus.Confirmed;

		Members = [..Members];

		foreach(var i in ConsensusViolators.Select(i => Members.Find(j => j.Generator == i)))
		{
			e.AffectUser(i.Generator).AverageUptime = 0;
			Members.Remove(i);
		}

		foreach(var i in ConsensusMemberLeavers.Select(i => Members.Find(j => j.Generator == i)))
		{
			var a = e.AffectUser(i.Generator);
			
			a.AverageUptime = (a.AverageUptime + Id - i.Since)/(a.AverageUptime == 0 ? 1 : 2);
			
			Members.Remove(i);

			Mcv.Log?.Report(this, $"Left - Round {Id} - {a}");

			///if(Mcv.Settings.Generators.Any(i => i.Id == a.Id))
			///	Debugger.Break();
		}

		foreach(var i in e.Candidates.TakeLast(Mcv.Net.MembersMaximum - Members.Count).ToArray())
		{
			var c = e.AffectCandidate(i.Generator);
			
			c.Since = Id + Mcv.JoinToVote;
			
			e.Candidates.Remove(c);
			Members.Add(c);
		}

		Funds = [..Funds];
		Funds.RemoveAll(i => ConsensusFundLeavers.Contains(i));
		Funds.AddRange(ConsensusFundJoiners);


		if(Id > 0)
		{
			var d = ConsensusTime.Days - Previous.ConsensusTime.Days;
			
			if(d > 0) /// day switched
			{
				
				foreach(var i in Members.Select(i => e.AffectUser(i.Beneficiary)))
				{
					i.EnergyNext += d * Net.EnergyDailyEmission / Members.Count;
					i.Spacetime	 += d * (McvNet.SpacetimeDayEmission + e.Spaces.Skip(ConsensusTime.Days).Take(d).Sum()) / Members.Count;
				}
			}
		}

		Absorb(e);
		
		Confirmed = true;
		Mcv.LastConfirmedRound = this;
		Mcv.Tail.RemoveWhere(i => i.Id < Id - Net.P);
		Mcv.Confirmed?.Invoke(this);

		UpdateNextVoting();
	}

	public void UpdateNextVoting()
	{
		var r = Mcv.GetRound(Id + Mcv.JoinToVote);
		
		r.Senders = Id < Mcv.JoinToVote ? [..Members]
										  :
										  [..Members.Where(i => i.Since <= Id)];
		r.UpdateVoters();
	}

	public virtual void	ConfirmForeign(Execution execution)
	{
		///	var ows = Outworlds.Where(i => i.Operation is IccOperation o && execution.Friends.Find(o.ToNet).OutStatus != IccTransferStatus.FormedAndPending).ToArray();

		foreach(var txs in IccTransactions.GroupBy(i => i.Value))
		{
			foreach(var i in txs)
				i.Key.OutgoingPrelock(execution);

			var s = execution.Friends.Affect(new StringId(txs.Key));

			s.OutStatus = IccTransferStatus.FormedAndPending;
			s.LastOutgoingTransfer = new IccpTransfer
									 {
									 	Id = s.LastOutgoingTransfer == null ? 0 : (s.LastOutgoingTransfer.Id + 1),
									 	Transactions = [..txs.Select(i => i.Key)]
									 };

			Mcv.FriendTransferFormed?.Invoke(execution, s);
		}


		foreach(var i in ConsensusIncomingTransfers)
		{
			var t = Mcv.FriendTransferRequests.Find(j => Bytes.Equal(j.Hash, i))
					??
					throw new ConfirmationException(this, []);

			var f = execution.Friends.Affect(new StringId(t.From));
			f.LastIncomingTransfer = new IccpTransferResult {Hash = t.Hash, Results = new bool[t.Transactions.Length]};

			for(int j = 0; j < t.Transactions.Length; j++)
			{	
				f.LastIncomingTransfer.Results[j] = t.Transactions[j].IncomingExecute(execution);
			}

			Mcv.FriendTransferRequests.Remove(t);
		}

 		foreach(var i in ConsensusOutgoingTransfers)
 		{
 			if(!Mcv.FriendTransferResults.TryGetValue(i, out var to))
				throw new ConfirmationException(this, []);

			var f = execution.Friends.Affect(new StringId(to));

			for(int j = 0; j < i.Results.Length; j++)
			{
				if(i.Results[j])
					f.LastOutgoingTransfer.Transactions[j].OutgoingConfirm(execution);
				else
					f.LastOutgoingTransfer.Transactions[j].OutgoingRollback(execution);
			}
 
			f.OutStatus = IccTransferStatus.Confirmed;
 
 			Mcv.FriendTransferResults.Remove(i);
 		}

//		foreach(var i in Mcv.Subnets.TailGraphEntities.Where(i => i.OutStatus == OutTransactionStatus.Confirmed && i.OutOperations.Any()))
//		{
//			//Call(new TransactionIcca
//			//		{ 
//			//		Net			= i.Name,
//			//		Nonce		= i.OutNonce + 1,
//			//		Peers		= r.Members.Select(i => i.GraphPpcIPs[0]).ToArray(),
//			//		Operations	= i.OutOperations
//			//		}, Flow);
//
//			i.OutOperations = [];
//			i.OutNonce++;
//			i.OutStatus = OutTransactionStatus.Sent;
//		}

		foreach(var i in ConsensusOutworlds)
		{
			var e = OutworldTransactions.Find(j => j.User == i.User && j.Id == i.Id);

			if(i.Approved)
			{
				(e.Operation as IOutworldOperation).SuccessExecute(execution, e);
			} 
			//else
			//	execution.AffectUser(e.Generator).AverageUptime -= 10;
		
			OutworldTransactions.Remove(e);
		}

		OutworldTransactions.RemoveAll(i => i.Expiration < execution.Time);
	}

	public void Hashify()
	{
		var ms = new MemoryStream();
		var mw = new Writer(ms, Net.Constructor);

		var s = new Blake2Stream();
		var w = new Writer(s, Net.Constructor);

		w.Write(Mcv.GraphHash);
		w.Write(Id > 0 ? Previous.Hash : Mcv.Net.Cryptography.ZeroHash);
		Write(w);

		Hash = s.Hash;

		mw.Write(Mcv.GraphHash);
		mw.Write(Id > 0 ? Previous.Hash : Mcv.Net.Cryptography.ZeroHash);
		Write(mw);
			
		if(NodeGlobals.DumpRoundOnHashify)
		{
			var b = new StringBuilder();
			b.AppendLine(ms.ToArray().ToHex());
			b.AppendLine(Hash.ToHex());
			b.AppendLine(Mcv.GraphHash.ToHex());
			b.AppendLine((Id > 0 ? Previous.Hash : Mcv.Net.Cryptography.ZeroHash).ToHex());
			b.AppendLine(Id.ToString());
			b.AppendLine(ConsensusTime.ToString());
			b.AppendLine(ConsensusOperationCost.ToString());
			b.AppendLine(string.Join(" ", ConsensusMemberLeavers.AsReadOnly()));
			b.AppendLine(string.Join(" ", ConsensusViolators.AsReadOnly()));
			b.AppendLine(string.Join(" ", ConsensusFundJoiners.AsReadOnly()));
			b.AppendLine(string.Join(" ", ConsensusFundLeavers.AsReadOnly()));

			b.AppendLine($"{nameof(ConsensusTransactions)}: ");
			foreach(var i in ConsensusTransactions)
				i.Dump(Mcv.Net, "\t", b);
			
			b.Append($"{nameof(ConsensusIncomingTransfers)}: ");
			b.AppendLine(string.Join(" ", ConsensusIncomingTransfers.Select(i => i.ToHex())));
			
			b.AppendLine($"{nameof(ConsensusOutgoingTransfers)}: ");
			foreach(var i in ConsensusOutgoingTransfers)
				i.Dump("\t", b);
			
			b.AppendLine($"{nameof(ConsensusOutworlds)}: ");
			foreach(var i in ConsensusOutworlds)
				i.Dump("\t", b);
	
			File.WriteAllText(Path.Join(Mcv.Databasepath, $"{Id}.r"), b.ToString());
		}
	}

	public virtual void WriteGraphState(Writer writer)
	{
		writer.Write7BitEncodedInt(Id);
		writer.Write(Hash);
		writer.Write(Bandwidths, writer.Write7BitEncodedInt64);
		writer.Write(Funds);
		writer.Write(Spacetimes, writer.Write7BitEncodedInt64);

		writer.Write(ConsensusTime);
		writer.Write7BitEncodedInt64(ConsensusOperationCost);
		writer.Write(OutworldTransactions);
		writer.Write(IccTransactions, writer.WriteVirtual, writer.WriteASCII);
	}

	public virtual void ReadGraphState(Reader reader)
	{
		Id						= reader.Read7BitEncodedInt();
		Hash					= reader.ReadHash();
		Bandwidths				= reader.ReadArray(reader.Read7BitEncodedInt64);
		Funds					= reader.ReadList<PublicKey>();
		Spacetimes				= reader.ReadArray(reader.Read7BitEncodedInt64);

		ConsensusTime			= reader.Read<Time>();
		ConsensusOperationCost	= reader.Read7BitEncodedInt64();
		OutworldTransactions	= reader.ReadList<OutworldTransaction>();
		IccTransactions			= reader.ReadOrderedDictionary(reader.ReadVirtual<IccpTransaction>,  reader.ReadASCII);
	}

	public virtual void Write(Writer writer)
	{
		writer.Write7BitEncodedInt(Id);
		writer.Write(ConsensusTime);
		writer.Write7BitEncodedInt64(ConsensusOperationCost);
		writer.Write(ConsensusMemberLeavers);
		writer.Write(ConsensusViolators);
		writer.Write(ConsensusFundJoiners);
		writer.Write(ConsensusFundLeavers);
		writer.Write(ConsensusTransactions, i => i.WriteConfirmed(writer));
		writer.Write(ConsensusIncomingTransfers, writer.Write);
		writer.Write(ConsensusOutgoingTransfers);
		writer.Write(ConsensusOutworlds);
	}

	public virtual void Read(Reader reader)
	{
		Id							= reader.Read7BitEncodedInt();
		ConsensusTime				= reader.Read<Time>();
		ConsensusOperationCost		= reader.Read7BitEncodedInt64();
		ConsensusMemberLeavers		= reader.ReadArray<AutoId>();
		ConsensusViolators			= reader.ReadArray<AutoId>();
		ConsensusFundJoiners		= reader.ReadArray<PublicKey>();
		ConsensusFundLeavers		= reader.ReadArray<PublicKey>();
		ConsensusTransactions		= reader.Read(() =>	new Transaction {Round = this}, t => t.ReadConfirmed(reader)).ToArray();
		ConsensusIncomingTransfers	= reader.ReadArray(reader.ReadHash);
		ConsensusOutgoingTransfers	= reader.ReadArray<IccpTransferResult>();
		ConsensusOutworlds			= reader.ReadArray<OutworldResult>();
	}

	public void Archive()
	{
		using var s = new MemoryStream();
		var w = new Writer(s, Net.Constructor);

		Write(w);
		w.Write(Hash);

		Raw = s.ToArray();
	}

	public void Restore(byte[] raw)
	{
		Raw = raw;

		using var r = new Reader(raw, Net.Constructor);

		Read(r);
		Hash = r.ReadHash();
	}
}
