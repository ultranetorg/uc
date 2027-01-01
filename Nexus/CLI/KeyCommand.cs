using System.Reflection;
using Uccs.Net;
using Uccs.Rdn;

namespace Uccs.Nexus.CLI;

public class KeyCommand : NexusCommand
{
	public KeyCommand(NexusCli cli, List<Xon> args, Flow flow) : base(cli, args, flow)
	{
	}

	public KeyCommand()
	{
	}

	public CommandAction RequestAuthentication_RA()
	{
		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		const string @public = nameof(@public);
		const string user = nameof(user);
		const string net = nameof(net);
		const string application = nameof(application);

		a.Description = "Authenticates the specified user to transact in the specified network from the specified application";
		a.Arguments =	[
							new (@public,		PUBKEY, "Public key which are authorized to sign transactions"),
							new (user,			NAME, "Name of user in the specified network on whose behalf transactions are to be sent"),
							new (net,			NA, "Address of the network to where transactions are to be sent"),
							new (application,	STRING, "Identifier of the application"),
						];

		a.Execute = () =>	{

								var ar = VaultApi<AuthenticationResult>(new AuthenticateApc
																		{
																			Key  = GetPublicKey(@public),
																			User = GetString(user),
																			Net = GetString(net),
																			Application = GetString(application),
																		});
								return ar;
							};
		return a;
	}

	public CommandAction ConfirmAuthentication_CA()
	{
		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		const string @public = nameof(@public);
		const string session = nameof(session);
		const string trust = nameof(trust);

		a.Description = "Confirms pending authentication";
		a.Arguments =	[
							new (@public,	PUBKEY, "Public key to confirm authentication for"),
							new (session,	HEX, "Session Id"),
							new (trust,		TRUST, "Trust level"),
						];

		a.Execute = () =>	{
								if(Cli.Nexus.Vault == null)
									throw new VaultException(VaultError.NotPermittedOutsideVaultApplication);

								lock(Cli.Nexus.Vault)
								{
									var w = Cli.Nexus.Vault.FindWallet(GetPublicKey(@public))
											??
											throw new VaultException(VaultError.NotFound);
	
									var a = w.PendingAuthentications.Find(i => Bytes.Equal(i.Session, GetString(session).FromHex()))
											??
											throw new VaultException(VaultError.NotFound);
	
									w.AddAuthentication(GetPublicKey(@public), a.Application, a.Net, a.User, null, GetEnum<Trust>(trust));
			
									w.PendingAuthentications.Remove(a);
								}

								return null;
							};
		return a;
	}

	public CommandAction ListPendingAuthentications_LPA()
	{
		const string @public = nameof(@public);

		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Lists pending authentications for the specified account";
		a.Arguments =	[
							new Argument(@public, PUBKEY, "Public key to get pending authentications from"),
						];

		a.Execute = () =>	{
								if(Cli.Nexus.Vault == null)
									throw new VaultException(VaultError.NotPermittedOutsideVaultApplication);

								lock(Cli.Nexus.Vault)
								{
									var w = Cli.Nexus.Vault.FindWallet(GetPublicKey(@public))
											??
											throw new VaultException(VaultError.NotFound);

									Flow.Log.Dump(w.PendingAuthentications, ["Application", "Net", "User", "Session"], [i => i.Application, i => i.Net, i => i.User, i => i.Session.ToHex()]);	
								}

								return null;
							};
		return a;
	}

	public CommandAction ListAuthentications_LA()
	{
		const string @public = nameof(@public);

		var a = new CommandAction(this, MethodBase.GetCurrentMethod());

		a.Description = "Lists confirmed authentications for the specified key";
		a.Arguments =	[
							new Argument(@public, PUBKEY, "Public key to get confirmed authentications from"),
						];

		a.Execute = () =>	{
								if(Cli.Nexus.Vault == null)
									throw new VaultException(VaultError.NotPermittedOutsideVaultApplication);

								lock(Cli.Nexus.Vault)
								{
									var w = Cli.Nexus.Vault.FindWallet(GetPublicKey(@public))
											??
											throw new VaultException(VaultError.NotFound);

									Flow.Log.Dump(w.Authentications, ["Application", "Net", "User", "Session", "Trust"], [i => i.Application, i => i.Net, i => i.User, i => i.Session.ToHex(), i => i.Trust]);	
								}

								return null;
							};
		return a;
	}

}
