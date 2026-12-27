using System.Diagnostics;
using System.Net;

namespace Uccs.Net;

public class UserSessionSettings : Settings
{
	public string			User { get; set; }
	public byte[]			Session { get; set; }

	public UserSessionSettings() : base(NetXonTextValueSerializator.Default)
	{
	}
}

public class McvNodeSettings : SavableSettings
{
	public override string				FileName => $"Node{Extention}";

	public ApiServerSettings			Api { get; set; }
	public McvSettings					Mcv { get; set; }
	public PeeringSettings				Peering { get; set; } = new();
	public List<UserSessionSettings>	Sessions { get; set; } = [];
	public bool							ManualApprovalRequired { get; set; } = true;
	public bool							Log { get; set; }
	public int							CandidateTransactionslMaximum { get; set; } = 100_000;
	public int							PpcTimeout { get; set; } = 5000;
	public int							TransactingTimeout { get; set; } = 5*60*1000;
	public int							TransactionsKeepPeriod { get; set; } = 60; /// In seconds
	public int							OutgoingTransactionsMaximum { get; set; } = 1_000;

	public virtual long					Roles => Mcv?.Roles ?? 0;

	public McvNodeSettings() : base(NetXonTextValueSerializator.Default)
	{
	}

	public McvNodeSettings(string profile) : base(profile, NetXonTextValueSerializator.Default)
	{
		if(Debugger.IsAttached)
		{
			PpcTimeout = int.MaxValue;
			TransactingTimeout = int.MaxValue;
		}
	}
}
