using HarnasHub.Application.Features.Tactics.Shared;
using HarnasHub.Application.Features.Tactics.UpdateTactic;
using HarnasHub.Core.Enums;
using Xunit;

namespace HarnasHub.Tests.Application.Features.Tactics.UpdateTactic;

public class UpdateTacticCommandValidatorTests
{
	#region Private Fields

	private readonly UpdateTacticCommandValidator _validator = new();

	#endregion

	#region Public Methods

	[Fact]
	public void Should_accept_a_valid_command()
	{
		var step = Step() with { Points = [new TacticPointDto(0f, 1f, "Smoke z Palace")] };

		Assert.True(_validator.Validate(Command(step)).IsValid);
	}

	[Theory]
	[InlineData(-0.01f, 0.5f)]
	[InlineData(1.01f, 0.5f)]
	[InlineData(0.5f, -0.01f)]
	[InlineData(0.5f, 1.01f)]
	public void Should_reject_a_point_outside_the_radar(float x, float y)
	{
		var step = Step() with { Points = [new TacticPointDto(x, y, null)] };

		Assert.False(_validator.Validate(Command(step)).IsValid);
	}

	[Fact]
	public void Should_reject_an_empty_name()
	{
		Assert.False(_validator.Validate(Command(Step()) with { Name = "" }).IsValid);
	}

	[Fact]
	public void Should_require_five_players_with_distinct_slots()
	{
		var command = Command(Step());

		AssertError(command with { Players = [.. command.Players.Take(4)] }, "pięciu graczy");
		AssertError(command with { Players = [.. command.Players.Take(4), command.Players[0]] }, "pięciu graczy");
		AssertError(command with { Players = null! }, "pięciu graczy");
	}

	[Fact]
	public void A_player_is_a_member_or_a_role_but_not_both()
	{
		var command = Command(Step());
		command.Players[0] = command.Players[0] with { AssignedUserId = Guid.NewGuid(), AssignedRole = TeamRole.AWPer };

		AssertError(command, "nie obie naraz");
	}

	[Fact]
	public void A_point_is_for_a_player_or_a_role_but_not_both()
	{
		var step = Step() with { Points = [new TacticPointDto(0.5f, 0.5f, "x", null, Guid.NewGuid(), TeamRole.AWPer)] };

		AssertError(Command(step), "nie obu naraz");
	}

	[Fact]
	public void Should_limit_the_steps_and_keep_them_in_time_order()
	{
		AssertError(Command(), "od 1 do 20");
		AssertError(Command([.. Enumerable.Range(0, 21).Select(_ => Step())]), "od 1 do 20");
		AssertError(Command(Step(20), Step(null), Step(10)), "wcześniejszy");
		Assert.True(_validator.Validate(Command(Step(10), Step(null), Step(10))).IsValid);
		AssertError(Command(Step() with { Title = "" }), "tytuł");
	}

	[Fact]
	public void Should_reject_bad_positions()
	{
		var position = new TacticStepPositionDto(1, 0.5f, 0.5f, []);

		AssertError(Command(Step() with { Positions = [position, position] }), "jedną pozycję");
		AssertError(Command(Step() with { Positions = [position with { Path = [0.1f] }] }), "za dużo punktów");
		AssertError(Command(Step() with { Positions = [position with { Path = [.. Enumerable.Repeat(0.1f, 26)] }] }), "za dużo punktów");
	}

	[Fact]
	public void Should_limit_the_throws()
	{
		var grenade = new TacticThrowDto(1, GrenadeType.Smoke, null, null, 0.5f, 0.5f);

		AssertError(Command(Step() with { Throws = [.. Enumerable.Repeat(grenade, 11)] }), "Za dużo rzutów");
		AssertError(Command([.. Enumerable.Repeat(Step() with { Throws = [.. Enumerable.Repeat(grenade, 9)] }, 5)]), "Za dużo rzutów");
		AssertError(Command(Step() with { Throws = [grenade with { ThrowX = 0.5f }] }), "obu współrzędnych");
	}

	#endregion

	#region Private Methods

	private void AssertError(UpdateTacticCommand command, string message) =>
		Assert.Contains(_validator.Validate(command).Errors, e => e.ErrorMessage.Contains(message));

	private static TacticStepDto Step(int? second = null) =>
		new(TacticPhase.Setup, second, "Ustawienie", null, null, null, [], [], []);

	private static UpdateTacticCommand Command(params TacticStepDto[] steps) =>
		new(Guid.NewGuid(), "Eco rush B", EconomyType.Eco, "Notatka", TacticContentFactory.DefaultPlayers(), [.. steps]);

	#endregion
}
