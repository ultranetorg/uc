using System.Diagnostics;
using System.Net;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;

namespace Uccs.Nexus;

public class Vault
{
	public const string																UltranetWalletRoaming = "uwr";
	public const string																UltranetWalletLocal = "uwl";
	public const string																PrivateKeyExtention = "pk";

	Flow																			Flow;
	public List<Wallet>																Wallets = new();
	public IEnumerable<WalletKey>													UnlockedKeys => Wallets.SelectMany(i => i.Keys);
	public VaultSettings															Settings;
	public Zone																		Zone;
	public Cryptography																Cryptography;
	internal VaultApiServer															ApiServer;
	public IPasswordAsker															PasswordAsker = new ConsolePasswordAsker();

	public Func<string, byte[], string, string, PublicKey, AuthenticationChoice>	AuthenticationRequested;
	public Func<PublicKey, Authentication, string, bool>							AuthorizationRequested;
	public Action<object, string>													UnlockRequested;

	public readonly static string[]		PasswordWarning =  ["There is no way to recover Key passwords. Back it up in some reliable location.",
															"Make it long. This is the most critical factor. Choose nothing shorter than 15 characters, more if possible.",
															"Use a mix of characters. The more you mix up letters (upper-case and lower-case), numbers, and symbols, the more potent your password is, and the harder it is for a brute force attack to crack it.",
															"Avoid common substitutions. Password crackers are hip to the usual substitutions. Whether you use DOORBELL or D00R8377, the brute force attacker will crack it with equal ease.",
															"Don't use memorable keyboard paths. Much like the advice above not to use sequential letters and numbers, do not use sequential keyboard paths either (like qwerty)."];

	public Vault(string profile, Zone zone, VaultSettings settings, Flow flow)
	{
		Zone			= zone;
		Cryptography	= Cryptography.ByZone(zone);
		Settings		= settings;
		Flow			= flow;
		
		Directory.CreateDirectory(Settings.Profile);

		if(Directory.Exists(Settings.Profile))
		{
			foreach(var i in Directory.EnumerateFiles(Settings.Profile, "*." + UltranetWalletRoaming))
			{
				var l = Path.Join(Settings.Profile, Path.GetFileNameWithoutExtension(i) + "." + UltranetWalletLocal);

				Wallets.Add(new Wallet(this, Path.GetFileNameWithoutExtension(i), File.ReadAllBytes(i), File.Exists(l) ? File.ReadAllBytes(l) : null));
			}
		}

		if(settings.Api != null)
		{
			ApiServer = new VaultApiServer(this, settings.Api, Flow);
		}
	}

	public Vault(Zone zone, VaultSettings settings, Flow flow)
	{
		Zone			= zone;
		Cryptography	= Cryptography.ByZone(zone);
		Settings		= settings;
		Flow			= flow;
	}
	
	public void Stop()
	{
		Flow.Abort();

		ApiServer?.Stop();
	}

	public WalletKey Find(PublicKey address)
	{
		foreach(var i in Wallets)
			foreach(var j in i.Keys)
				if(j.Public == address)
					return j;

		return null;
	}

	public WalletKey Find(string name)
	{
		foreach(var i in Wallets)
			foreach(var j in i.Keys)
				if(j.Alias == name)
					return j;

		return null;
	}

	public Wallet FindWallet(string name)
	{
		return Wallets.Find(i => string.Compare(i.Name, name ?? Wallet.Default, true) == 0);
	}

	public Wallet FindWallet(PublicKey key)
	{
		return Wallets.Find(i => i.Keys.Any(j => j.Public == key));
	}

	public Wallet CreateWallet(string name, string password, int accounts)
	{
		if(string.IsNullOrWhiteSpace(name) || name.Length > 256 || name.Any(i => System.IO.Path.GetInvalidFileNameChars().Contains(i)))
			throw new VaultException(VaultError.InvalidWalletName);

		if(Wallets.Any(i => i.Name == name))
			throw new VaultException(VaultError.AlreadyExists);

		var w = new Wallet(this, name, Enumerable.Range(0, accounts).ToDictionary(i => Secp256k1Key.Create(), i => (string)null), password);

		Wallets.Add(w);

		return w;
	}

	public Wallet CreateWallet(string name, IDictionary<Secp256k1Key, string> keys, string password)
	{
		var w = new Wallet(this, name, keys, password);

		return w;
	}

	public Wallet CreateWallet(string name, byte[] roaming)
	{
		var w = new Wallet(this, name, roaming, null);
		return w;
	}

	public void AddWallet(string name, byte[] roaming)
	{
		if(FindWallet(name) != null)
			throw new VaultException(VaultError.AlreadyExists);

		var w = new Wallet(this, name, roaming, null);

		Wallets.Add(w);
		
		w.SaveRoaming();
	}

	public Wallet AddWallet(string name, IDictionary<Secp256k1Key, string> keys, string password)
	{
		if(FindWallet(name) != null)
			throw new VaultException(VaultError.AlreadyExists);

		var w = CreateWallet(name, keys, password);

		w.SaveRoaming();

		Wallets.Add(w);

		return w;
	}

	public bool IsUnlocked(PublicKey address)
	{
		return Find(address)?.Secret != null;
	}

	public void DeleteWallet(string name)
	{
		name = (name ?? Wallet.Default);

		var w = Wallets.FirstOrDefault(i => i.Name == name);
		
		if(w == null)
			throw new VaultException(VaultError.NotFound);

		File.Delete(w.RoamingPath(w.Name));
		File.Delete(w.LocalPath(w.Name));

		Wallets.Remove(w);
	}

	public bool IsAuthenticated(string user, string application, string net, byte[] session)
	{
		var h = new Authentication {User = user, Application = application, Net = net, Session = session}.Hashify();

		return Wallets.Any(i => i.AuthenticationHashes.Contains(h, Bytes.EqualityComparer));
	}

	public AuthenticationResult Authenticate(string application, string net, string user, byte[] logo, PublicKey key)
	{
		var c = AuthenticationRequested?.Invoke(application, logo, net, user, key);
	
		if(c != null)
		{
			if(c.Waiting)
				return null; 

			var w = FindWallet(c.PublickKey);
		
			if(w == null)
				throw new VaultException(VaultError.NotFound);
		
			var n = w.AddAuthentication(c.PublickKey, application, net, user, logo, c.Trust);
		
			return new AuthenticationResult {Signer = c.PublickKey, Session = n.Session};
		} 
		else
			throw new VaultException(VaultError.Rejected);
	}

	public AuthorizationResult Authorize(CryptographyType cryptography, string net, string operation, string user, byte[] session, byte[] hash, bool manualapprovalrequired, Flow flow)
	{
		if(string.IsNullOrWhiteSpace(net) || session.Length != Cryptography.HashLength)
			throw new VaultException(VaultError.IncorrectArgumets);

		var h = new	Authentication {Net = net, User = user, Session = session}.Hashify();

		var w = Wallets.Find(i => i.AuthenticationHashes.Contains(h, Bytes.EqualityComparer));
	
		if(w == null)
			throw new VaultException(VaultError.NotAuthorized);
	
		if(w.Locked)
			UnlockRequested?.Invoke(null,w.Name);
	
		if(w.Locked)
			throw new VaultException(VaultError.Locked);
			
		var au = w.Authentications.FirstOrDefault(i => Bytes.Equal(i.Session, session));

		if(au == null)
			throw new VaultException(VaultError.Corrupted);
	
		if(au.Trust == Trust.AskEveryTime || manualapprovalrequired)
			if(!AuthorizationRequested(au.Key, au, operation))
				throw new VaultException(VaultError.NotAuthorized);

		var acc = w.Keys.Find(i => i.Public == au.Key);

		return	new AuthorizationResult
				{
					Signer = au.Key, 
					Signature = cryptography switch 
					{
						CryptographyType.No		=> Cryptography.No.Sign(acc.Secret, hash, SigningFeatures.None),
						CryptographyType.Mcv	=> Cryptography.Mcv.Sign(acc.Secret, hash, SigningFeatures.None),
						CryptographyType.Iccp	=> Cryptography.Iccp.Sign(acc.Secret, hash, SigningFeatures.None),
						_ => throw new VaultException(VaultError.UnknownCtyptography)
					}
				};
	}
}
