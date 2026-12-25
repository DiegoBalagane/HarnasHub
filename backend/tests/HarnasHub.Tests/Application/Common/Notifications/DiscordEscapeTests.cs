using HarnasHub.Application.Common.Notifications;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Application.Features.Results.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Xunit;

namespace HarnasHub.Tests.Application.Common.Notifications;

public class DiscordEscapeTests
{
	#region Public Methods

	[Theory]
	[InlineData("Zenek", "Zenek")]
	[InlineData("[kliknij](https://zly.example/a_b)", @"\[kliknij\](https://zly.example/a_b)")]
	[InlineData("**x** _y_ ~~z~~ `c` ||s||", @"\*\*x\*\* \_y\_ \~\~z\~\~ \`c\` \|\|s\|\|")]
	[InlineData("<@&123>", @"\<@&123\>")]
	[InlineData("a\r\n# b", @"a \# b")]
	[InlineData("steam://connect/1.2.3.4:27015", "steam://connect/1.2.3.4:27015")]
	[InlineData(null, "")]
	public void Escapes_formatting_but_keeps_bare_links(string? text, string expected) =>
		Assert.Equal(expected, DiscordMessage.Escape(text));

	[Fact]
	public void Keeps_the_formatting_and_links_of_the_application_around_escaped_names()
	{
		var message = MatchResultFormatter.Format("[Zli](https://zly.example)", 13, 7, "Mirage", "https://hub.test/results/1");

		Assert.Contains(@"vs **\[Zli\](https://zly.example)**: **13:7**", message);
		Assert.EndsWith("https://hub.test/results/1", message);
	}

	[Fact]
	public void Escapes_the_title_opponent_and_place_of_an_event()
	{
		var calendarEvent = new Event { Title = "[t]", Opponent = "a*b", Location = "x_y", Type = EventType.Match, StartsAtUtc = DateTime.UtcNow };

		var message = MatchEventFormatter.Updated(calendarEvent);

		Assert.Contains(@"**\[t\]** vs a\*b", message);
		Assert.EndsWith(@"@ x\_y", message);
	}

	#endregion
}
