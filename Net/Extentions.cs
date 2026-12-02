namespace Uccs.Net;

public static class Extentions
{
	static readonly char[] InvalidFileNameChars = [' ', ..Path.GetInvalidFileNameChars()];

	public static string EscapeFilePath(this string path)
	{
		return InvalidFileNameChars.Aggregate(path, (s, c) => s.Replace(c.ToString(), $" {(ushort)c} "));
	}

	public static string UnescapeFilePath(this string path)
	{
		return InvalidFileNameChars.Aggregate(path, (s, c) => s.Replace($" {(ushort)c} ", c.ToString()));
	}

	public static bool IsSet(this long x, Role bit)
	{
		return (x & (long)bit) != 0;
	}

	public static Unit SumMoney<T>(this IEnumerable<T> e, Func<T, Unit> by)
	{
		var s = Unit.Zero;

		foreach(var i in e)
		{
			s = s + by(i);
		}

		return s;
	}
// 
// 	public static T NearestBy<T>(this IEnumerable<T> e, Func<T, PublicKey> by, PublicKey account, int nonce)
// 	{
// 		return e.MinBy(m => Cryptography.Hash(by(m).Bytes, [..account.Bytes, (byte)(nonce>>24), (byte)(nonce>>16), (byte)(nonce>>8), (byte)nonce]), Bytes.Comparer);
// 	}
// 
// 	public static T NearestBy<T>(this IEnumerable<T> e, byte[] x, byte[] y, int nonce)
// 	{
// 		return e.MinBy(m => Cryptography.Hash([..x, ..y, (byte)(nonce>>24), (byte)(nonce>>16), (byte)(nonce>>8), (byte)nonce]), Bytes.Comparer);
// 	}

	public static T NearestBy<T>(this IEnumerable<T> items, byte[] signature)
	{
		var h = BitConverter.ToUInt32(signature) % items.Count();
		int k = 0;

		foreach(var i in items)
		{
			if(k == h)
				return i;
			k++;
		}

		throw new IntegrityException();
	}

	//public static T NearestBy<T>(this T[] e, int x)
	//{
	//	return e[x % e.Length];
	//}
	//
	//public static T NearestBy<T>(this List<T> e, int x)
	//{
	//	return e[x % e.Count];
	//}
 
	public static IEnumerable<T> OrderByHash<T>(this IEnumerable<T> e, Func<T, byte[]> by, byte[] hash)
	{
		return e.OrderBy(i => Cryptography.Hash(by(i), hash), Bytes.Comparer);
	}
//  
// 		public static IEnumerable<Generator> OrderByHash(this IEnumerable<Generator> e, byte[] hash)
// 		{
// 			return e.OrderBy(i => Cryptography.Hash(i.Address.Bytes, hash), Bytes.Comparer);
// 		}
//  
// 		public static IEnumerable<Vote> OrderByHash(this IEnumerable<Vote> e, byte[] hash)
// 		{
// 			return e.OrderBy(i => Cryptography.Hash(i.Generator.Bytes, hash), Bytes.Comparer);
// 		}

	public static byte[] ReadHash(this Reader r)
	{
		return r.ReadBytes(Cryptography.HashLength);
	}

	public static byte[] ReadSignature(this Reader r)
	{
		return r.ReadBytes(Cryptography.SignatureLength);
	}

	public static T[] RemoveAt<T>(this T[] s, int index)
	{
		T[] dest = new T[s.Length - 1];
		
		if(index > 0 )
			Array.Copy(s, 0, dest, 0, index);
		
		if( index < s.Length - 1 )
			Array.Copy(s, index + 1, dest, index, s.Length - index - 1);
		
		return dest;

		//var d = new T[s.Length - 1];
		//
		//Array.Copy(s, d, d.Length);
		//
		//if(index != s.Length-1)
		//	d[index] = s[s.Length-1];
		//
		//return d;
	}

	public static T[] Remove<T>(this T[] arr, T e)
	{
		var i = Array.IndexOf(arr, e);

		if(i == -1)
		{
			return arr;
		}

		return RemoveAt(arr, i);
	}

	public static T[] Replace<T>(this T[] arr, T old, T with)
	{
		var i = Array.IndexOf(arr, old);

		if(i == -1)
			throw new ArgumentException();
		

		T[] x = [..arr];
		x[i] = with;

		return x;
	}
}
