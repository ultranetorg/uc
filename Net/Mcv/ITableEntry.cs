namespace Uccs.Net;

public abstract class EntityId : IBinarySerializable, IEquatable<EntityId>, IComparable<EntityId>, ITypeCode
{
	public abstract int				Bucket { get; }

	public abstract int				CompareTo(EntityId other);
	public abstract bool			Equals(EntityId other);
	public abstract void			Read(Reader reader);
	public abstract void			Write(Writer writer);
	public override abstract bool	Equals(object obj);

	public static byte[]			BucketToBytes(int id) => [(byte)id, (byte)(id >> 8), (byte)(id >> 16)];
	
	byte[]							_Raw;

	public byte[] Raw
	{
		get
		{
			if(_Raw != null)
				return _Raw;

			using var s = new MemoryStream();
			var w = new Writer(s);
								
			Write(w);
								
			return _Raw = s.ToArray();
		}
	}

	public static int BytesToBucket(byte[] id)
	{
		if(id.Length >= 3) return id[0] | id[1] << 8 | ((id[2] & 0xf) << 16); /// for 20 bit bucket
		if(id.Length == 2) return id[0] | id[1] << 8;
 		
		return id[0];
	}

 	public static bool operator == (EntityId left, EntityId right)
 	{
 		return left is null && right is null || left is not null && left.Equals((object)right); /// object cast is IMPORTANT!!
 	}
 
 	public static bool operator != (EntityId left, EntityId right)
 	{
 		return !(left == right);
 	}

	public override int GetHashCode()
	{
		return Bucket.GetHashCode();
	}

}

public interface IBaseTableEntry
{
	bool		Deleted { get; }

	object		Clone();
	void		Cleanup(Round lastInCommit);

	void		ReadMain(Reader reader);
	void		WriteMain(Writer writer);

	public byte[] ToMain(Constructor constructor)
	{
		var s = new MemoryStream();
		var w = new Writer(s, constructor);
								
		WriteMain(w);
								
		return s.ToArray();
	}
}

public interface ITableEntry<ID> : IBaseTableEntry where ID : EntityId
{
	ID			Id { get; set; }
}

public interface IHolder
{
	bool		IsPermitted(Execution executions, Type operation, AutoId signer);
}

public interface IExpirable
{
	short	Expiration { get; set; }

	bool IsExpired(Time time) 
	{
		return time.Days > Expiration;
	}

	bool CanRenew(Time time, Time duration)
	{
		return Expiration + duration.Days - time.Days < Time.FromYears(Mcv.EntityRentYearsMax).Days;
	}

	public void WriteExpirable(Writer writer)
	{
		writer.Write(Expiration);
	}

	public void ReadExpirable(Reader reader)
	{
		Expiration  = reader.ReadInt16();
	}

	public void Copy(IExpirable a)
	{ 
		a.Expiration = Expiration;
	}
}

public interface ISpacetimeHolder : IHolder, IAssetHolder
{
	bool		Free { get; set; }

	public void WriteSpacetimeHolder(Writer writer)
	{
		writer.Write(Free);
	}

	public void ReadSpacetimeHolder(Reader reader)
	{
		Free = reader.ReadBoolean();
	}

	public void Copy(ISpacetimeHolder a)
	{ 
		a.Free = Free;
	}
}

public interface ISpaceConsumer : IExpirable
{
	long		Space { get; set; }

	public void WriteSpaceConsumer(Writer writer)
	{
		writer.Write7BitEncodedInt64(Space);
		writer.Write(Expiration);
	}

	public void ReadSpaceConsumer(Reader reader)
	{
		Space	 	= reader.Read7BitEncodedInt64();
		Expiration 	= reader.ReadInt16();
	}

	public void Copy(ISpaceConsumer a)
	{ 
		a.Space			= Space;
		a.Expiration	= Expiration;
	}
}

public interface IEnergyHolder : IHolder
{
	int			EnergyRating { get; set; }
	int			EnergyRatingDay { get; set; }

	public void Copy(IEnergyHolder a)
	{ 
		a.EnergyRating		= EnergyRating;
		a.EnergyRatingDay	= EnergyRatingDay;
	}

	public void WriteEnergyHolder(Writer writer)
	{
		writer.Write7BitEncodedInt(EnergyRating);
		writer.Write7BitEncodedInt(EnergyRatingDay);
	}

	public void ReadEnergyHolder(Reader reader)
	{
		EnergyRating	= reader.Read7BitEncodedInt();
		EnergyRatingDay = reader.Read7BitEncodedInt();
	}

	public void ResetIfTime(Time time)
	{
 		if(time.Days > EnergyRatingDay)
		{
			EnergyRating = 0;
			EnergyRatingDay = (int)time.Days;
		}
	}
}