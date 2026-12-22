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
	public long							SpaceMaximum;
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

		w.Write(Mcv.Net.Zone);
		w.WriteASCII(Mcv.Net.Address);
		w.Write(RoundId);
		w.Write(Generator);
		w.WriteBytes(RawPayload);

		return s.Hash;
	}

	protected virtual void WritePayload(Writer writer)
	{
		writer.Write7BitEncodedInt(Try);
		writer.Write(Time);
		writer.Write7BitEncodedInt64(SpaceMaximum);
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
		Try								= reader.Read7BitEncodedInt();
		Time							= reader.Read<Time>();
		SpaceMaximum					= reader.Read7BitEncodedInt64();
		TargetHash						= reader.ReadBytes(Cryptography.HashLength);

		Leavers							= reader.ReadArray<AutoId>();
		///FundJoiners					= reader.ReadArray<AccountAddress>();
		///FundLeavers					= reader.ReadArray<AccountAddress>();
		Violators						= reader.ReadArray<AutoId>();

		Transactions					= reader.ReadArray(() => {
																	var t = new Transaction {Vote = this};
																	t.Read(reader);
																	return t;
																 });

		OutworldResults					= reader.ReadArray<OutworldResult>();
		RelatumTransferRequests			= reader.ReadArray(reader.ReadBytes);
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
		log.Report(this, $"RoundId {RoundId}");
		log.Report(this, $"Signature {Signature.ToHex()}");
		log.Report(this, $"Hash {Hashify().ToHex()}");
		log.Report(this, $"Time {Time}");
		log.Report(this, $"SpaceMaximum {SpaceMaximum}");
		log.Report(this, $"RawPayload {RawPayload.ToHex()}");

		foreach(var m in round.Senders)
			log.Report(this, $"Sender {m}");

		foreach(var t in Transactions)
		{	
			log.Report(this, $"----Transaction {t}" );
			log.Report(this, $"----NearestBy {round.Senders.NearestBy(round.Mcv.GraphHash, t.User, t.Nonce).Generator}");
			log.Report(this, $"----Signature {t.Signature.ToHex()}" );
			log.Report(this, $"----Hash {t.Hashify(Mcv.Net).ToHex()}" );
			log.Report(this, $"----Nonce {t.Nonce}");
			log.Report(this, $"----Tag {t.Tag?.ToHex()}");
			log.Report(this, $"----User{t.User}");

			foreach(var i in t.Operations)
				log.Report(this, $"--------Operation {i}");
		}
	}

}
