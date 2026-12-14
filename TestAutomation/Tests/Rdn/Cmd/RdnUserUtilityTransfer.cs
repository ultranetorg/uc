using System;
using Uccs.Rdn;
using Uccs.Net;

using TestAutomation.ParamProber;

namespace TestAutomation.Tests.Rdn;

/// <summary>
/// Check that the `asset t` (transfer) command works as expected.
/// - Basic smoke testing: successful transfer;
/// - Not enough funds for a transfer, failure expected;
/// - Nonexistent receiver entity id, failure expected;
/// - Nonexistent sender entity id, failure expected;
/// - Bad signer test, exception expected;
/// Each command line parameter is input tested.
/// </summary>
[TestType(TestType.CommandLine)]
class RdnUserUtilityTransfer : RdnTest
{
	Actor a1, a2;

	public RdnUserUtilityTransfer() : base("Rdn User Utility Transfer Test") {}

	public override void Init()
	{
		CreateMinimalNetwork();

		a1 = CreateActor(topUp: true);
		a2 = CreateActor(topUp: false);
	}

	public override void Logic()
	{
		// Basic smoke testing: successful transfer.
		NetExec(a1.Os, $"asset t from=User/{a1.User.Id} to=User/{a2.User.Id} what=100st by={a1.User.Name}");

		// Not enough funds - expected to fail.
		NetExec(a2.Os, $"asset t from=User/{a2.User.Id} to=User/{a1.User.Id} what=1000st by={a2.User.Name} aor=expectfailure");

		// Nonexistent receiver entity id. Expected to fail.
		NetExec(a1.Os, $"asset t from=User/{a1.User.Id} to=User/5016 what=100st by={a1.User.Name} aor=expectfailure");

		// Nonexistent sender entity id. Expected to fail.
		NetExec(a1.Os, $"asset t from=User/5016 to=User/{a2.User.Id} what=100st by={a1.User.Name} aor=expectfailure");

		// Bad signer. Exception expected.
		ExpectException(() => NetExec(a1.Os, $"asset t from=User/{a1.User.Id} to=User/{a2.User.Id} what=100st by={a2.User.Name} aor=expectfailure"));

		CmdFuzzTests();
	}

	void CmdFuzzTests()
	{
		void a(string s, ProbeType pt) { ExpectException(() => NetExec(a1.Os, s)); };

		Prober.Probe($"asset t from={{0}} to=User/{a2.User.Id} what=100st by={a1.User.Name}", a);
		Prober.Probe($"asset t from=User/{a1.User.Id} to={{0}} what=100st by={a1.User.Name}", a);
		// A bare number is not an amount anymore (it needs an asset name), so no probe type is excluded.
		Prober.Probe($"asset t from=User/{a1.User.Id} to=User/{a2.User.Id} what={{0}} by={a1.User.Name}", a);
		Prober.Probe($"asset t from=User/{a1.User.Id} to=User/{a2.User.Id} what=100st by={{0}}", a);
		Prober.Probe($"asset t from=User/{a1.User.Id} to=User/{a2.User.Id} what=100st by={a1.User.Name} aor={{0}}", a);
	}

}
