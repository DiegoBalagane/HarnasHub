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

	[Theory]
	[InlineData("""{ "1": "AWPer", "76561190000000001x": "AWPer" }""", "wpis nr 2")]
	[InlineData("""{ "SecretNick": "AWPer" }""", "wpis nr 1")]
	[InlineData("""{ "76561190000000001": "SecretNick" }""", "wpis nr 1")]
	[InlineData("""{ "1": { "76561190000000001": "AWPer" } }""", "wpis nr 1")]
	[InlineData("""{ "76561190000000001": 5 }""", "wpis nr 1")]
	[InlineData("{\n\"76561190000000001\": SecretNick }", "wiersz 2")]
	public void Parse_ErrorsPointToTheEntryWithoutQuotingTheFile(string json, string place)
	{
		var error = Assert.Throws<RoleFileException>(() => RoleMap.Parse(json));

		Assert.Contains(place, error.Message);
		Assert.DoesNotContain("76561190000000001", error.Message);
		Assert.DoesNotContain("SecretNick", error.Message);
		Assert.DoesNotContain("'S'", error.Message);
	}

	#endregion
}
