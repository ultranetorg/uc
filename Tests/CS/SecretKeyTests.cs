using System.Security.Cryptography;
using Org.BouncyCastle.Security;
using Uccs.Net;
using Uccs.Nexus;
using Xunit;

namespace Uccs.Tests;

public class SecretKeyTests
{
 	[Fact]
 	public static void General()
 	{
		var r = new SecureRandom();

		var h = new byte[32];
		r.NextBytes(h);

		var k = Secp256k1Key.Create();
		var kk = Secp256k1Key.Create();

		var s = Cryptography.Mcv.Sign(k, h, SigningFeatures.None);
		var sd = Cryptography.Mcv.Sign(k, h, SigningFeatures.Deterministic);


		Assert.True(k.Public == PublicKey.Parse(k.Public.ToString()));
		Assert.True(Cryptography.Mcv.Verify(k.Public, h, s));
		Assert.True(Cryptography.Mcv.Verify(k.Public, h, sd));
		Assert.False(Cryptography.Mcv.Verify(kk.Public, h, s));
					
		var v = new Vault(Zone.Test, new VaultSettings{}, new Flow());

		string p = "password";
		
		var w = v.CreateWallet("123", p, 1);
		
		var raw = w.ToRawRoaming();

		w.Lock();
		w.Unlock(p);

		w.ToRawRoaming();

		var w1 = v.CreateWallet("2", w.ToRawRoaming());
		w1.Unlock(p);
		
		Assert.Equal(w.Keys, w1.Keys, EqualityComparer<WalletKey>.Create((a, b) =>	{
																						return Bytes.EqualityComparer.Equals(a.Secret.Secret, b.Secret.Secret) && a.Alias == b.Alias;
																					}));
		//Assert.True(k == AccountKey.Load(Cryptography.Normal, k.Save(Cryptography.Normal, "123"), "123"));
 	}
}
