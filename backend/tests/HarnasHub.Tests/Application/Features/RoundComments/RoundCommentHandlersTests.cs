#region Usings

using HarnasHub.Application.Features.RoundComments.AddRoundComment;
using HarnasHub.Application.Features.RoundComments.DeleteRoundComment;
using HarnasHub.Application.Features.RoundComments.GetRoundComments;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.RoundComments;

public class RoundCommentHandlersTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly Guid _match = Guid.NewGuid();
	private readonly Guid _author = Guid.NewGuid();

	#endregion

	#region Constructors

	public RoundCommentHandlersTests()
	{
		_db.MatchResults.Add(new MatchResult { Id = _match, Opponent = "X" });
		_db.Users.Add(new User { Id = _author, DiscordId = "1", DisplayName = "Ann", AccessLevel = AccessLevel.Player });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Fact]
	public async Task A_comment_is_stored_trimmed_and_listed_with_names()
	{
		await Add(2, "  later ", _author);
		await Add(1, "first", null);

		var list = (await Get(new TestCurrentUserService(Guid.NewGuid()))).Value;

		Assert.Equal(["first", "later"], list.Select(c => c.Text));
		Assert.Equal(("Ann", "Ann", false), (list[1].AuthorName, list[1].TaggedName, list[1].CanDelete));
	}

	[Fact]
	public async Task Unknown_match_or_player_is_rejected()
	{
		var handler = new AddRoundCommentHandler(_db, new TestCurrentUserService(_author), new TestRealtimeNotifier());

		var noMatch = await handler.Handle(new AddRoundCommentCommand(Guid.NewGuid(), 1, "x", null), CancellationToken.None);
		var noPlayer = await handler.Handle(new AddRoundCommentCommand(_match, 1, "x", Guid.NewGuid()), CancellationToken.None);

		Assert.Equal("RoundComments.MatchNotFound", noMatch.FirstError.Code);
		Assert.Equal("RoundComments.PlayerNotFound", noPlayer.FirstError.Code);
		Assert.Empty(_db.RoundComments);
	}

	[Theory]
	[InlineData(true, "Player", false, true)]
	[InlineData(false, "Player", false, false)]
	[InlineData(false, "Manager", false, true)]
	[InlineData(false, "Player", true, true)]
	public async Task The_author_or_staff_deletes(bool isAuthor, string role, bool isCoach, bool allowed)
	{
		await Add(1, "x", null);
		var user = new TestCurrentUserService(isAuthor ? _author : Guid.NewGuid(), role, isCoach);
		var id = _db.RoundComments.Single().Id;
		Assert.Equal(allowed, (await Get(user)).Value.Single().CanDelete);

		var result = await new DeleteRoundCommentHandler(_db, user, new TestRealtimeNotifier())
			.Handle(new DeleteRoundCommentCommand(_match, id), CancellationToken.None);

		Assert.Equal(allowed, !result.IsError);
		Assert.Equal(allowed ? 0 : 1, _db.RoundComments.Count());
	}

	[Theory]
	[InlineData(0, "x", false)]
	[InlineData(1, "", false)]
	[InlineData(100, "x", true)]
	[InlineData(101, "x", false)]
	public void Validator_checks_round_and_text(int round, string text, bool valid) =>
		Assert.Equal(valid, new AddRoundCommentValidator().Validate(new AddRoundCommentCommand(_match, round, text, null)).IsValid);

	[Fact]
	public void Validator_limits_the_text_length() =>
		Assert.False(new AddRoundCommentValidator()
			.Validate(new AddRoundCommentCommand(_match, 1, new string('a', 501), null)).IsValid);

	#endregion

	#region Private Methods

	private async Task Add(int round, string text, Guid? tagged) =>
		Assert.False((await new AddRoundCommentHandler(_db, new TestCurrentUserService(_author), new TestRealtimeNotifier())
			.Handle(new AddRoundCommentCommand(_match, round, text, tagged), CancellationToken.None)).IsError);

	private Task<ErrorOr.ErrorOr<List<HarnasHub.Application.Features.RoundComments.Shared.RoundCommentDto>>> Get(TestCurrentUserService user) =>
		new GetRoundCommentsHandler(_db, user).Handle(new GetRoundCommentsQuery(_match), CancellationToken.None);

	#endregion
}
