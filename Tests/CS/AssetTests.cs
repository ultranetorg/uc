using System.Text.Json;
using Uccs.Net;
using Uccs.Rdn;
using Xunit;

namespace Uccs.Tests;

public static class AssetTests
{
 	[Fact]
 	public static void SchemeNetQuery()
 	{
		void check(string a) => Assert.True(AssetAmount.Parse(a).ToString() == a);

		check("123spacetime");
		check("123spacetime:by");

		Assert.Throws<FormatException>(() => check("123"));
		Assert.Throws<FormatException>(() => check("spacetime"));
		Assert.Throws<FormatException>(() => check(""));
	}
}
