using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Text;
using Uccs.Net;

namespace TestAutomation;

/// <summary>
/// A father key the TA network uses: a named secret key that is put into a test OS wallet.
/// </summary>
public class Father
{
	public SecretKey	Key { get; }
	public string		Name => Key.Tag;

	public Father(SecretKey key)
	{
		Key = key;
	}
}

/// <summary>
/// Everything TestAutomation needs from the environment: paths, the wallet password and
/// the father keys. It replaces the globals that used to come from the private `uo` repo.
/// </summary>
public static class TaEnvironment
{
	public static string Tmp => Environment.GetEnvironmentVariable("UO_Tmp")
								?? throw new Exception("Set the UO_Tmp environment variable to a folder for temporary storage.");

	public static string Password => Environment.GetEnvironmentVariable("UO_Secrets.Password");

	/// <summary> The TestAutomation project folder, recorded at build time by `TestAutomation.csproj`. </summary>
	public static readonly string TaDir = typeof(TaEnvironment).Assembly
											.GetCustomAttributes<AssemblyMetadataAttribute>()
											.FirstOrDefault(i => i.Key == nameof(TaDir))?.Value
											?? throw new Exception($"{nameof(TaDir)} assembly metadata is missing: check TestAutomation.csproj.");

	public static readonly string UcRoot = Path.GetDirectoryName(TaDir);

	/// <summary> How many father keys there are. A default test group of three OSes with `f=2` each reserves six. </summary>
	public const int FatherCount = 16;

	public static readonly Father[] Fathers = Enumerable.Range(0, FatherCount).Select(CreateFather).ToArray();

	static Father CreateFather(int i)
	{
		var name = $"f{i:000}";
		var seed = SHA256.HashData(Encoding.UTF8.GetBytes($"Ultranet TestAutomation father {name}"));

		return new Father(new SecretKey(seed, name));
	}

	/// <summary>
	/// Every network has the same Father0 public key built into UC (`McvNet.Father0Signer`).
	/// Its private key is not public, so TA gives its own networks a test Father0 instead,
	/// whose private key is `Fathers[0]`. All TA nodes run in this process and use the same
	/// `Rdn.TA` and `Fair.TA` objects, so setting the field on them is enough.
	/// Call this before any node starts, as genesis reads the key.
	/// </summary>
	public static void UseTestFather0()
	{
		var field = typeof(McvNet).GetField(nameof(McvNet.Father0Signer), BindingFlags.Instance | BindingFlags.Public)
					?? throw new Exception($"{nameof(McvNet)}.{nameof(McvNet.Father0Signer)} is not a public instance field anymore: update {nameof(TaEnvironment)}.{nameof(UseTestFather0)}.");

		// Strip tag to match original format.
		var key = new PublicKey(Fathers[0].Key.Puplic.Bytes);

		foreach(McvNet net in new McvNet[] {Uccs.Rdn.Rdn.TA, Uccs.Fair.Fair.TA})
		{
			if(net.Zone != Zone.TA)
				throw new Exception($"{net.GetType().Name} is not a TA network.");

			field.SetValue(net, key);

			if(!net.Father0Signer.Bytes.SequenceEqual(key.Bytes))
				throw new Exception($"Could not set the test Father0 on {net.GetType().Name}.");
		}
	}
}
