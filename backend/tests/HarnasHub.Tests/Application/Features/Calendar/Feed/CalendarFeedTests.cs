#region Usings

using HarnasHub.Application.Features.Calendar.GetCalendarFeed;
using HarnasHub.Application.Features.Calendar.GetCalendarFeedToken;
using HarnasHub.Application.Features.Calendar.RevokeCalendarFeed;
using HarnasHub.Application.Features.Calendar.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Security;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Options;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Calendar.Feed;

public class CalendarFeedTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly CalendarFeedTokens _tokens = new(Options.Create(new JwtSettings { Secret = new string('s', 64) }));
	private readonly User _user = new() { Id = Guid.NewGuid(), DiscordId = "1", DisplayName = "A", AccessLevel = AccessLevel.Player };

	#endregion

	#region Constructors

	public CalendarFeedTests()
	{
		_db.Users.Add(_user);
		_db.Events.Add(new Event { Id = Guid.NewGuid(), Title = "Training", StartsAtUtc = DateTime.UtcNow.AddDays(1) });
		_db.Events.Add(new Event { Id = Guid.NewGuid(), Title = "Ancient", StartsAtUtc = DateTime.UtcNow.AddDays(-40) });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_valid_token_returns_recent_and_future_events()
	{
		var feed = await Feed(await CurrentToken());

		Assert.Matches("SUMMARY:[^\r\n]*: Training", feed.Value);
		Assert.DoesNotContain("Ancient", feed.Value);
	}

	[Fact]
	public async Task A_wrong_token_and_a_guest_get_not_found()
	{
		var token = await CurrentToken();
		Assert.Equal(CalendarErrors.FeedNotFound, (await Feed(token + "0")).FirstError);

		_user.AccessLevel = AccessLevel.Guest;
		await _db.SaveChangesAsync();

		Assert.Equal(CalendarErrors.FeedNotFound, (await Feed(token)).FirstError);
	}

	[Fact]
	public async Task Signing_out_everywhere_invalidates_the_link()
	{
		var token = await CurrentToken();

		_user.SessionVersion++;
		await _db.SaveChangesAsync();

		Assert.True((await Feed(token)).IsError);
	}

	[Fact]
	public async Task Revoking_replaces_the_link()
	{
		var old = await CurrentToken();

		var replaced = await new RevokeCalendarFeedHandler(_db, new TestCurrentUserService(_user.Id), _tokens)
			.Handle(new RevokeCalendarFeedCommand(), CancellationToken.None);

		Assert.NotEqual(old, replaced.Value.Token);
		Assert.True((await Feed(old)).IsError);
		Assert.False((await Feed(replaced.Value.Token)).IsError);
	}

	[Fact]
	public void The_builder_escapes_folds_and_leaves_out_private_fields()
	{
		var feed = CalendarFeedBuilder.Build(
		[
			new Event
			{
				Id = Guid.NewGuid(),
				Title = "a;b,c\\d\ne " + new string('ą', 80),
				Opponent = "Rivals",
				Location = "secret-location",
				Url = "https://secret.example",
				StartsAtUtc = new DateTime(2026, 12, 1, 18, 0, 0, DateTimeKind.Utc)
			}
		]);

		var lines = feed.Split("\r\n");
		var unfolded = feed.Replace("\r\n ", "");
		Assert.StartsWith("BEGIN:VCALENDAR\r\n", feed);
		Assert.EndsWith("END:VCALENDAR\r\n", feed);
		Assert.All(lines, line => Assert.True(System.Text.Encoding.UTF8.GetByteCount(line) <= 75));
		Assert.DoesNotContain("\n", string.Concat(lines));
		Assert.Contains(@"a\;b\,c\\d\ne ", unfolded);
		Assert.Contains(" vs Rivals", unfolded);
		Assert.Contains("DTSTART:20261201T180000Z", unfolded);
		Assert.DoesNotContain("secret", unfolded);
	}

	#endregion

	#region Private Methods

	private async Task<string> CurrentToken() =>
		(await new GetCalendarFeedTokenHandler(_db, new TestCurrentUserService(_user.Id), _tokens)
			.Handle(new GetCalendarFeedTokenQuery(), CancellationToken.None)).Value.Token;

	private Task<ErrorOr.ErrorOr<string>> Feed(string token) =>
		new GetCalendarFeedHandler(_db, _tokens).Handle(new GetCalendarFeedQuery(_user.Id, token), CancellationToken.None);

	#endregion
}
