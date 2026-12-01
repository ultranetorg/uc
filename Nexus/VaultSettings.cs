using System.Net;

namespace Uccs.Nexus;

public class VaultSettings : SavableSettings
{
	public ApiServerSettings	Api { get; protected set; }
	public bool					CreateFirstKeyIfEmpty { get; set; } = true;

	public VaultSettings() : base(NetXonTextValueSerializator.Default)
	{
	}

	public VaultSettings(NexusSettings settings) : base(settings.Profile, NetXonTextValueSerializator.Default)
	{
		Api	=	new ApiServerSettings
				{
					Local				= settings.Api.Local,
					Public				= settings.Api.Public,
					AdminPasswordHash	= settings.Api.AdminPasswordHash,
					Ssl					= settings.Api.Ssl,
				};

		if(!File.Exists(Path))
		{
			Save();
		}
	}
}
