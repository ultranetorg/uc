namespace Uccs.Net;

public class Vote : IBinarySerializable
{
	public int							ParentId => RoundId - Mcv.Net.P;

	public bool							BroadcastConfirmed;
	public Round						Round;
	byte[]								_Hash;
	byte[]								_RawPayload;
	Mcv									Mcv;

	public AutoId						Generator;
	public int							RoundId;
	public int							Try; /// revote if consensus not reached
	public Time							Time;
	public byte[]						TargetHash;
	public AutoId[]						Leavers = [];
	///public AccountAddress[]			FundJoiners = {};
	///public AccountAddress[]			FundLeavers = {};
	public AutoId[]						Violators = [];
	public byte[][]						RelatumTransferRequests = [];
	public IccpTransferResult[]			RelatumTransferConfirmations = [];
	public Transaction[]				Transactions = [];
	public byte[]						Signature { get; set; }
	public OutworldResult[]				OutworldResults = {};

	public int							TransactionCountExcess;
	public bool							Restored => TargetHash != null;

	public VoteStatus					Status;

	public bool Valid
	{
		get
		{
			foreach(var i in Transactions)
			{
				if(i.Expiration < RoundId)
					return false;

				if(!i.Valid(Mcv))
					return false;
			}

			return true;
		}
	}

	public byte[] Hash
	{ 
		get
		{
			if(_Hash == null)
			{
				_Hash = Hashify();
			}

			return _Hash;
		}
	}

	public byte[] RawPayload
	{
		get
		{ 
			if(_RawPayload == null)
			{
				var s = new MemoryStream();
				var w = new Writer(s, Mcv.Net.Constructor);

				WritePayload(w);

				_RawPayload = s.ToArray();
			}
		
			return _RawPayload; 
		}

		set { _RawPayload = value; }
	}

	public Vote(Mcv c)
	{
		Mcv = c;
	}

	public override string ToString()
	{
		return $"{RoundId}, {Generator}, Try={Try}, T/O={Transactions.Length}/{Transactions.Sum(i => i.Operations.Length)}, {nameof(TargetHash)}={TargetHash?.ToHex()}, {nameof(Violators)}={{{Violators.Length}}}, {nameof(Leavers)}={{{Leavers.Length}}}, Time={Time}, BroadcastConfirmed={BroadcastConfirmed}";
	}
	
	public void AddTransaction(Transaction t)
	{
		t.Vote = this;
		Transactions = Transactions.Prepend(t).ToArray();
	}
	
	public void Sign(Secp256k1Key generator, SigningFeatures deterministic)
	{
		Signature = Mcv.Net.Cryptography.Sign(generator, Hashify(), deterministic);
	}

	public byte[] Hashify()
	{
		var s = new Blake2Stream();
		var w = new Writer(s, Mcv.Net.Constructor);

		w.Write((byte)Mcv.Net.Zone);
		w.WriteUtf8(Mcv.Net.Address);
		w.Write7BitEncodedInt(RoundId);
		w.Write(Generator);
		w.WriteBytes(RawPayload);

		return s.Hash;
	}

	protected virtual void WritePayload(Writer writer)
	{
		writer.Write7BitEncodedInt(Try);
		writer.Write(Time);
		writer.Write(TargetHash);

		writer.Write(Leavers);
		///writer.Write(FundJoiners);
		///writer.Write(FundLeavers);
		writer.Write(Violators);

		writer.Write(Transactions, t => t.Write(writer));

		writer.Write(OutworldResults);
		writer.Write(RelatumTransferRequests, writer.WriteBytes);
		writer.Write(RelatumTransferConfirmations);
	}

	protected virtual void ReadPayload(Reader reader)
	{
		Try							= reader.Read7BitEncodedInt();
		Time						= reader.Read<Time>();
		TargetHash					= reader.ReadBytes(Cryptography.HashLength);

		Leavers						= reader.ReadArray<AutoId>();
		///FundJoiners				= reader.ReadArray<AccountAddress>();
		///FundLeavers				= reader.ReadArray<AccountAddress>();
		Violators					= reader.ReadArray<AutoId>();

		Transactions				 = reader.ReadArray(() =>	{
																	var t = new Transaction {Vote = this};
																	t.Read(reader);
																	return t;
																});

		OutworldResults				= reader.ReadArray<OutworldResult>();
		RelatumTransferRequests		= reader.ReadArray(reader.ReadBytes);
		RelatumTransferConfirmations	= reader.ReadArray<IccpTransferResult>();
	}

	public void Write(Writer writer)
	{
		writer.Write7BitEncodedInt(RoundId);
		writer.Write(Generator);
		writer.WriteBytes(Signature);
		writer.WriteBytes(RawPayload);
	}

	public void Read(Reader reader)
	{
		RoundId		= reader.Read7BitEncodedInt();
		Generator	= reader.Read<AutoId>();
		Signature	= reader.ReadBytes();
		_RawPayload	= reader.ReadBytes();
	}

	public void Restore()
	{
		if(!Restored)
		{
			using var r = new Reader(RawPayload, Mcv.Net.Constructor);
			ReadPayload(r);
		}
	}

	public void Dump(Round round, Log log)
	{
		foreach(var m in round.Senders)
			log.ReportWarning(this, $"Member {m}");

		foreach(var t in Transactions)
		{	
			log.ReportWarning(this, $"----Transaction {t}" );
			log.ReportWarning(this, $"----NearestBy {round.Senders.NearestBy(t.Signature).Generator}");
			log.ReportWarning(this, $"----Signature {t.Signature.ToHex()}" );
			log.ReportWarning(this, $"----Hash {t.Hashify(Mcv.Net).ToHex()}" );
			//log.ReportWarning(this, $"----Zone {t.Net.Zone}");
			//log.ReportWarning(this, $"----Net {t.Net.Address}");
			//log.ReportWarning(this, $"----Member {t.Member}");
			log.ReportWarning(this, $"----Nonce {t.Nonce}");
			log.ReportWarning(this, $"----Expiration {t.Expiration}");
			log.ReportWarning(this, $"----Tag {t.Tag?.ToHex()}");
			log.ReportWarning(this, $"----User{t.User}");
			//log.ReportWarning(this, $"----Sponsored {t.UserCreationRequest}");

			foreach(var i in t.Operations)
				log.ReportWarning(this, $"--------Operation {i}");
		}

		log.ReportWarning(this, $"RoundId {RoundId}");
		log.ReportWarning(this, $"Signature {Signature.ToHex()}");
		log.ReportWarning(this, $"Hash {Hashify().ToHex()}");
		log.ReportWarning(this, $"RawPayload {RawPayload.ToHex()}");
	}

}
