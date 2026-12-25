#region Usings

using HarnasHub.Application.Features.ProBenchmarks.Shared;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Tools.Benchmarks;

public class RoleMapTests
{
	#region Public Methods

	[Fact]
	public void Resolve_PrefersTheMostSpecificKey()
	{
		var roles = RoleMap.Parse("""
			{
			  // comment
			  "1": { "default": "Rifler", "CT": "Support", "Nuke": "Lurker", "Nuke:CT": "AWPer" },
			}
			""");

		Assert.Equal(TeamRole.AWPer, roles.Resolve(1, MapName.Nuke, MapSide.CT));
		Assert.Equal(TeamRole.Lurker, roles.Resolve(1, MapName.Nuke, MapSide.T));
		Assert.Equal(TeamRole.Support, roles.Resolve(1, MapName.Mirage, MapSide.CT));
		Assert.Equal(TeamRole.Rifler, roles.Resolve(1, MapName.Mirage, MapSide.T));
		Assert.Null(roles.Resolve(2, MapName.Mirage, MapSide.T));
	}

	[Fact]
	public void Parse_IgnoresUnfilledTemplateEntries()
	{
		var roles = RoleMap.Parse("{ \"1\": \"\", // nick\n }");

		Assert.Null(roles.Resolve(1, MapName.Mirage, MapSide.T));
	}

	[Theory]
	[InlineData("""{ "nick": "AWPer" }""")]
	[InlineData("""{ "1": "Sniper" }""")]
	[InlineData("""{ "1": "3" }""")]
	[InlineData("""{ "1": { "Vertigo": "AWPer" } }""")]
	[InlineData("""{ "1": 5 }""")]
	[InlineData("""[ "1" ]""")]
	[InlineData("not json")]
	public void Parse_RejectsMistakes(string json) => Assert.Throws<RoleFileException>(() => RoleMap.Parse(json));

	#endregion
}
