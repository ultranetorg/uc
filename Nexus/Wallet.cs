using System.Security.Cryptography;

namespace Uccs.Nexus;

public class AuthenticationChoice
{
	public PublicKey		PublickKey { get; set; }
	public Trust			Trust { get; set; }
	public bool				Waiting { get; set; }
}

public class Authentication : IBinarySerializable
{
	public PublicKey	Key { get; set; }
	public string		User { get; set; }
	public string		Application { get; set; }
	public string		Net { get; set; }
	public Trust		Trust { get; set; }
	public byte[]		Logo { get; set; }
	public byte[]		Session { get; set; }

	public Authentication()
	{
	}

	public void Read(Reader reader)
	{
		Key			= reader.Read<PublicKey>();
		User		= reader.ReadUtf8();
		Application = reader.ReadUtf8();
		Net			= reader.ReadUtf8();
		Trust		= reader.Read<Trust>();
		Logo		= reader.ReadBytes();
		Session		= reader.ReadBytes();
	}

	public void Write(Writer writer)
	{
		writer.Write(Key);
		writer.WriteUtf8(User);
		writer.WriteUtf8(Application);
		writer.WriteUtf8(Net);
		writer.Write(Trust);
		writer.WriteBytes(Logo);
		writer.WriteBytes(Session);
	}

	public byte[] Hashify()
	{
		var s = new Blake2Stream();
		var w = new Writer(s);

		w.WriteUtf8(Net);
		w.WriteUtf8(User);
		w.WriteBytes(Session);

		return s.Hash;
	}
}

public class WalletKey : IBinarySerializable
{
	public string						Alias { get; set; } 
	public Secp256k1Key					Secret { get; set; }
	public PublicKey					Public  => Secret.Public;
	public Wallet						Wallet;

	public WalletKey()
	{ 
	}

	public WalletKey(Wallet vault)
	{
		Wallet = vault;
	}

	public WalletKey(Wallet vault, string alias, Secp256k1Key key)
	{
		Wallet = vault;
		Alias = alias;
		Secret = key;
	}

	public override string ToString()
	{
		return $"{Alias}, {Public}";
	}

	public void Write(Writer writer)
	{
		writer.WriteUtf8(Alias);
		writer.Write(Secret.Secret);
	}

	public void Read(Reader reader)
	{
		Alias		= reader.ReadUtf8();
		Secret		= new Secp256k1Key(reader.ReadBytes(Cryptography.PrivateKeyLength));
	}
}

public class Wallet
{
	public string						Name {get;set; }
	public List<WalletKey>				Keys = [];
	public byte[]						RoamingEncrypted;
	public byte[]						LocalEncrypted;
	public byte[]						Password;
	public byte[]						Salt;
	public Vault						Vault;
	public List<byte[]>					AuthenticationHashes = [];
	public List<Authentication>			Authentications = [];
	public List<Authentication>			PendingAuthentications = [];

	public bool							Locked => RoamingEncrypted != null;
	public string						RoamingPath(string name) => System.IO.Path.Combine(Vault.Settings.Profile, name + "." + Vault.UltranetWalletRoaming);
	public string						LocalPath(string name) => System.IO.Path.Combine(Vault.Settings.Profile, name + "." + Vault.UltranetWalletLocal);

	public const string			Default = "default";

	public Wallet(Vault vault, string name, byte[] roaming, byte[] local)
	{
		Name = name ?? Default;
		Vault = vault;

		using var r = new Reader(roaming);
		RoamingEncrypted = r.ReadBytes();

		if(local != null)
		{
			using var l = new Reader(local);
			AuthenticationHashes	= l.ReadList(() => l.ReadBytes(Cryptography.HashLength));
			LocalEncrypted			= l.ReadBytes();
		}
	}

	public Wallet(Vault vault, string name, IDictionary<Secp256k1Key, string> keys, string password)
	{
		Name		= name ?? Default;
		Vault		= vault;
		Salt		= RandomNumberGenerator.GetBytes(Cryptography.PasswordSaltLength);
		Password	= Vault.Cryptography.HashifyPassword(password, Salt);
		Keys		= keys.Select(i => new WalletKey(this, i.Value, i.Key)).ToList();
	}

	byte[] EncryptRoaming()
	{
		if(RoamingEncrypted != null)
			throw new VaultException(VaultError.Locked);

		var es = new MemoryStream();
		var ew = new Writer(es);

		ew.Write(Keys);

		return Encrypt(es.ToArray());
	}

	byte[] EncryptLocal()
	{
		if(LocalEncrypted != null)
			throw new VaultException(VaultError.Locked);

		var s = new MemoryStream();
		var w = new Writer(s);

		w.Write(Authentications);

		return Encrypt(s.ToArray());
	}

	public byte[] ToRawRoaming()
	{
		var s = new MemoryStream();
		var w = new Writer(s);

		w.WriteBytes(RoamingEncrypted ?? EncryptRoaming());

		return s.ToArray();
	}

	public byte[] ToRawLocal()
	{
		var s = new MemoryStream();
		var w = new Writer(s);

		w.Write(AuthenticationHashes, w.Write);
		w.WriteBytes(LocalEncrypted ?? EncryptLocal());

		return s.ToArray();
	}

	internal void SaveRoaming()
	{
		File.WriteAllBytes(RoamingPath(Name), ToRawRoaming());
	}

	internal void SaveLocal()
	{
		File.WriteAllBytes(LocalPath(Name), ToRawLocal());
	}

	public WalletKey AddKey(string alias, byte[] key, string tag)
	{
		if(RoamingEncrypted != null)
			throw new VaultException(VaultError.Locked);

		if(key != null && key.Length != Cryptography.PrivateKeyLength)
			throw new VaultException(VaultError.IncorrectArgumets);

		if(key != null && Keys.Any(i => Bytes.Equal(i.Secret.Secret, key)))
			throw new VaultException(VaultError.AlreadyExists);

		var a = new WalletKey(this, alias, key == null ? Secp256k1Key.Create(tag) : new Secp256k1Key(key, tag));
		
		Keys.Add(a);

		SaveRoaming();

		return a;
	}

	public void DeleteKey(WalletKey account)
	{
		Keys.Remove(account);
	
		SaveRoaming();
	}

	public void Lock()
	{
		if(Locked)
			return;

		RoamingEncrypted = EncryptRoaming();
		LocalEncrypted = EncryptLocal();

		Keys.Clear();
		Password = null;
		Salt = null;
	}

	public void Unlock(string password)
	{
		if(!Locked)
			return;

		using var rr = new Reader(Decrypt(RoamingEncrypted, password));
		Keys = rr.ReadList(() => { var a = new WalletKey(this); a.Read(rr); return a; });

		if(LocalEncrypted != null)
		{
			using var lr = new Reader(Decrypt(LocalEncrypted, password));
			Authentications = lr.ReadList<Authentication>();
		}

		Salt				= RandomNumberGenerator.GetBytes(Cryptography.PasswordSaltLength);
		Password			= Vault.Cryptography.HashifyPassword(password, Salt);
		RoamingEncrypted	= null;
		LocalEncrypted		= null;
	}

	public void Rename(string name)
	{
		if(string.Compare(Name, name, true) == 0)
			return;

		if(Vault.FindWallet(name) != null)
			throw new VaultException(VaultError.AlreadyExists);


		var old = RoamingPath(name);

		if(File.Exists(RoamingPath(name)))
			throw new VaultException(VaultError.AlreadyExists);

		SaveRoaming();

		File.Delete(old);
				
		
		old = LocalPath(name);

		if(File.Exists(LocalPath(name)))
			throw new VaultException(VaultError.AlreadyExists);

		SaveLocal();

		File.Delete(old);

		Name = name;
	}

	byte[] Encrypt(byte[] data)
	{
        byte[] iv = RandomNumberGenerator.GetBytes(16);

		using(Aes aesAlg = Aes.Create())
		{
			aesAlg.Key = Password;
			aesAlg.IV = iv;

			var e = aesAlg.CreateEncryptor(aesAlg.Key, aesAlg.IV);
			
			byte[] en;
			
			using(var msEncrypt = new MemoryStream())
			{
				using(var es = new CryptoStream(msEncrypt, e, CryptoStreamMode.Write))
				{
					es.Write(data, 0, data.Length);
				}
				en = msEncrypt.ToArray();
			}

			var s = new MemoryStream();
			var w = new Writer(s);
			
			w.Write(1);
			w.WriteBytes(Salt);
			w.WriteBytes(iv);
			w.WriteBytes(en);

			return s.ToArray();
		}
	}

	byte[] Decrypt(byte[] data, string password)
	{
		using var r = new Reader(data);
			
		var v  = r.ReadInt32();

		if(v != 1)
			throw new VaultException(VaultError.NotSupported);

		var s = r.ReadBytes();
		var iv = r.ReadBytes();
		var en = r.ReadBytes();

		using var aes = Aes.Create();
		
		aes.Key = Vault.Cryptography.HashifyPassword(password, s);
		aes.IV = iv;

		ICryptoTransform decryptor = aes.CreateDecryptor(aes.Key, aes.IV);
		byte[] de;

		using var msDecrypt = new MemoryStream(en);
		using var csDecrypt = new CryptoStream(msDecrypt, decryptor, CryptoStreamMode.Read);
		using var msPlain = new MemoryStream();

		csDecrypt.CopyTo(msPlain);
		de = msPlain.ToArray();

		return de;
	}

	public Authentication AddAuthentication(PublicKey key, string application, string net, string user, byte[] logo, Trust trust)
	{
		if(application == null)
			throw new VaultException(VaultError.IncorrectArgumets);

		if(net == null)
			throw new VaultException(VaultError.IncorrectArgumets);

		foreach(var i in Authentications.Where(i => i.Key == key && i.Net == net && i.Application == application && i.User == user).ToArray())
		{
			Authentications.Remove(i);
			var h = i.Hashify();
			AuthenticationHashes.RemoveAll(i => i.SequenceEqual(h));
		}
			
		var a = new Authentication
				{
					Key			= key,
					User		= user,
					Application = application, 
					Logo		= logo, 
					Net			= net, 
					Session		= Cryptography.RandomBytes(32), 
					Trust		= trust
				};
			
		Authentications.Add(a);
		AuthenticationHashes.Add(a.Hashify());

		SaveLocal();
	
		return a;
	}

	//public Authentication FindAuthentication(string net, string application)
	//{
	//	return Authentications.Find(i => i.Net == net && i.Application == application);
	//}

	public void RemoveAuthentication(Authentication authentication)
	{
		Authentications.Remove(authentication);
		var h = authentication.Hashify();
		AuthenticationHashes.RemoveAll(i => i.SequenceEqual(h));

		SaveLocal();
	}

}
