#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class StepScheduleTests
{
	#region Public Methods

	[Fact]
	public void Of_two_close_moments_the_more_important_stays()
	{
		var steps = Arrange(30, 60f, new(PlayPhase.MidControl, 28), new(PlayPhase.ExecuteA, 30), new(PlayPhase.Plant, 34));

		Assert.Equal(["Setup 10", "ExecuteA 30", "Plant 34", "Other 59"], steps);
	}

	[Fact]
	public void A_long_wait_before_the_entry_gets_a_moment_in_the_middle() =>
		Assert.Equal(["Setup 10", "MapControl 40", "ExecuteA 70"], Arrange(70, 75f, new PhaseStart(PlayPhase.ExecuteA, 70)));

	[Fact]
	public void The_end_is_added_only_when_the_round_goes_on() =>
		Assert.Equal(["Setup 10", "ExecuteA 30"], Arrange(30, 40f, new PhaseStart(PlayPhase.ExecuteA, 30)));

	[Theory]
	[InlineData(3f, 0)]
	[InlineData(30f, 1)]
	[InlineData(33.9f, 1)]
	[InlineData(80f, 2)]
	public void A_grenade_belongs_to_the_last_moment_that_had_started(float second, int index) =>
		Assert.Equal(index, StepSchedule.IndexAt(
			[new(PlayPhase.Setup, 10), new(PlayPhase.ExecuteA, 30), new(PlayPhase.Plant, 34)], second));

	[Fact]
	public void A_path_keeps_its_corner_and_respects_the_limit()
	{
		var corner = new List<Spot>();
		for (var i = 0; i <= 10; i++)
		{
			corner.Add(new Spot(0, 0, 0, i * 0.05f, 0f));
		}

		for (var i = 1; i <= 10; i++)
		{
			corner.Add(new Spot(0, 0, 0, 0.5f, i * 0.05f));
		}

		var kept = Assert.Single(PathSimplifier.Between(corner, 12));
		Assert.Equal((0.5f, 0f), (kept.RadarX, kept.RadarY));

		var zigzag = Enumerable.Range(0, 60).Select(i => new Spot(0, 0, 0, i / 60f, i % 2 * 0.2f)).ToList();
		Assert.InRange(PathSimplifier.Between(zigzag, 12).Count, 0, 12);
		Assert.Empty(PathSimplifier.Between([SiteA, SiteB], 12));
	}

	#endregion

	#region Private Methods

	private static List<string> Arrange(int entry, float duration, params PhaseStart[] starts) =>
		StepSchedule.Arrange(new RoundPhases(DemoBombSite.A, entry, entry, starts), 10, duration)
			.Select(s => $"{s.Phase} {s.Second}")
			.ToList();

	#endregion
}
