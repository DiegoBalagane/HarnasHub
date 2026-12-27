#region Usings

using ErrorOr;
using HarnasHub.Application.Features.Goals.DeletePlayerGoal;
using HarnasHub.Application.Features.Goals.GetPlayerGoals;
using HarnasHub.Application.Features.Goals.SetPlayerGoal;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.Goals;

public class GoalHandlersTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly Guid _player = Guid.NewGuid();
	private readonly Guid _other = Guid.NewGuid();
	private readonly Guid _guest = Guid.NewGuid();

	#endregion

	#region Constructors

	public GoalHandlersTests()
	{
		_db.Users.Add(new User { Id = _player, DiscordId = "1", DisplayName = "A", AccessLevel = AccessLevel.Player });
		_db.Users.Add(new User { Id = _other, DiscordId = "2", DisplayName = "B", AccessLevel = AccessLevel.Player });
		_db.Users.Add(new User { Id = _guest, DiscordId = "3", DisplayName = "G", AccessLevel = AccessLevel.Guest });
		_db.SaveChanges();
	}

	#endregion

	#region Public Methods

	[Theory]
	[InlineData("Player", false, false)]
	[InlineData("Manager", false, true)]
	[InlineData("Player", true, true)]
	public async Task Only_staff_sets_goals_of_another_player(string role, bool isCoach, bool allowed)
	{
		var result = await Set(new TestCurrentUserService(_other, role, isCoach), _player);

		Assert.Equal(allowed, !result.IsError);
		if (!allowed)
		{
			Assert.Equal(ErrorType.Forbidden, result.FirstError.Type);
		}
	}

	[Fact]
	public async Task A_guest_cannot_have_a_goal()
	{
		var result = await Set(new TestCurrentUserService(_player, "Manager"), _guest);

		Assert.Equal("Goals.UnknownPlayer", result.FirstError.Code);
	}

	[Fact]
	public async Task Setting_the_same_statistic_again_replaces_the_goal()
	{
		var me = new TestCurrentUserService(_player);

		await Set(me, null, target: 1.0);
		await Set(me, null, target: 1.2, matches: 3);

		var goal = Assert.Single(_db.PlayerGoals);
		Assert.Equal((1.2, 3, _player), (goal.Target, goal.Matches, goal.UserId));
	}

	[Fact]
	public async Task Progress_uses_the_newest_matches_oldest_first_and_skips_missing_values()
	{
		await Set(new TestCurrentUserService(_player), null, GoalMetric.Kast, 70, 2);
		AddStat(daysAgo: 4, kast: 90);
		AddStat(daysAgo: 3, kast: 60);
		AddStat(daysAgo: 2, kast: 80);
		AddStat(daysAgo: 1, kast: null);
		await _db.SaveChangesAsync();

		var result = await new GetPlayerGoalsHandler(_db, new TestCurrentUserService(_player))
			.Handle(new GetPlayerGoalsQuery(null), CancellationToken.None);

		var goal = Assert.Single(result.Value);
		Assert.Equal([60d, 80d], goal.Values);
		Assert.Equal(1, goal.MetCount);
	}

	[Fact]
	public async Task A_player_cannot_read_or_delete_goals_of_another()
	{
		await Set(new TestCurrentUserService(_player), null);
		var stranger = new TestCurrentUserService(_other);
		var goalId = _db.PlayerGoals.Single().Id;

		var read = await new GetPlayerGoalsHandler(_db, stranger).Handle(new GetPlayerGoalsQuery(_player), CancellationToken.None);
		var delete = await new DeletePlayerGoalHandler(_db, stranger).Handle(new DeletePlayerGoalCommand(goalId), CancellationToken.None);

		Assert.Equal("Goals.NotYours", read.FirstError.Code);
		Assert.Equal("Goals.NotYours", delete.FirstError.Code);
		Assert.Single(_db.PlayerGoals);
	}

	[Fact]
	public async Task The_owner_deletes_a_goal_and_a_missing_one_is_reported()
	{
		var me = new TestCurrentUserService(_player);
		await Set(me, null);
		var goalId = _db.PlayerGoals.Single().Id;
		var handler = new DeletePlayerGoalHandler(_db, me);

		Assert.False((await handler.Handle(new DeletePlayerGoalCommand(goalId), CancellationToken.None)).IsError);
		Assert.Equal("Goals.NotFound", (await handler.Handle(new DeletePlayerGoalCommand(goalId), CancellationToken.None)).FirstError.Code);
	}

	[Theory]
	[InlineData(0, 5, false)]
	[InlineData(0.01, 1, true)]
	[InlineData(300, 20, true)]
	[InlineData(301, 5, false)]
	[InlineData(1, 0, false)]
	[InlineData(1, 21, false)]
	public void Validator_limits_target_and_matches(double target, int matches, bool valid) =>
		Assert.Equal(valid, new SetPlayerGoalCommandValidator()
			.Validate(new SetPlayerGoalCommand(null, GoalMetric.Rating, target, matches)).IsValid);

	#endregion

	#region Private Methods

	private Task<ErrorOr<Success>> Set(
		TestCurrentUserService user, Guid? target_, GoalMetric metric = GoalMetric.Rating, double target = 1.0, int matches = 5) =>
		new SetPlayerGoalHandler(_db, user).Handle(new SetPlayerGoalCommand(target_, metric, target, matches), CancellationToken.None);

	private void AddStat(int daysAgo, double? kast)
	{
		var match = new MatchResult { Id = Guid.NewGuid(), Opponent = "X", PlayedAtUtc = DateTime.UtcNow.AddDays(-daysAgo) };
		_db.MatchResults.Add(match);
		_db.PlayerMatchStats.Add(new PlayerMatchStat
		{
			Id = Guid.NewGuid(),
			MatchResultId = match.Id,
			UserId = _player,
			KastPercentage = kast
		});
	}

	#endregion
}
