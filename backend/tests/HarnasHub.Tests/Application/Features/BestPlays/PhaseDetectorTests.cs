#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class PhaseDetectorTests
{
	#region Public Methods

	[Fact]
	public void A_planted_round_goes_from_the_first_grenade_to_the_post_plant()
	{
		var phases = Detect(EntryOnA());

		Assert.Equal((DemoBombSite.A, 38, 40), (phases.Site, phases.EntryStart, phases.Entry));
		Assert.Equal(["ExecuteA 38", "Plant 50", "PostPlant 60"], Names(phases));
	}

	[Fact]
	public void Standing_on_mid_long_enough_is_mid_control_and_starts_with_its_grenade()
	{
		var play = Play(
			MapSide.T,
			[
				Player(1, 90, (0, TSpawn), (12, Mid), (40, SiteA)), Player(2, 90, (0, TSpawn), (12, Mid), (40, SiteA)),
				Player(3, 90, (0, TSpawn), (40, SiteA)), Player(4, 90, (0, TSpawn)), Player(5, 90, (0, TSpawn))
			],
			Five(6, 90, (0, At(0f, 3000f))),
			new PlayPlant(50f, 1, DemoBombSite.A, SiteA),
			[new LandedThrow(8f, Mid)]);

		var phases = Detect(Round(2, true, 0, [], play));

		// Without a grenade near A the entry begins five seconds before the group arrives.
		Assert.Equal(["MidControl 8", "ExecuteA 35", "Plant 50", "PostPlant 60"], Names(phases));
	}

	[Fact]
	public void Running_through_mid_is_not_control()
	{
		var play = Play(
			MapSide.T, Five(1, 90, (0, TSpawn), (12, Mid), (16, TSpawn), (40, SiteA)), Five(6, 90, (0, SiteB)),
			new PlayPlant(50f, 1, DemoBombSite.A, SiteA));

		Assert.False(Detect(Round(2, true, 0, [], play)).Has(PlayPhase.MidControl));
	}

	[Fact]
	public void A_group_with_grenades_that_leaves_the_other_site_is_a_fake()
	{
		var play = Play(
			MapSide.T, Five(1, 90, (0, TSpawn), (10, SiteB), (20, TSpawn), (50, SiteA)), Five(6, 90, (0, At(0f, 3000f))),
			new PlayPlant(60f, 1, DemoBombSite.A, SiteA),
			[new LandedThrow(9f, SiteB), new LandedThrow(11f, SiteB)]);

		var phases = Detect(Round(2, true, 0, [], play));

		Assert.Equal(20, phases.Starts.Single(s => s.Phase == PlayPhase.Rotation).Second);
	}

	[Theory]
	[InlineData(3, true)]
	[InlineData(2, false)]
	public void Without_a_plant_three_on_a_site_make_it_the_target(int entering, bool found)
	{
		var team = Enumerable.Range(1, 5)
			.Select(id => id <= entering ? Player(id, 90, (0, TSpawn), (30, SiteB)) : Player(id, 90, (0, TSpawn)))
			.ToList();

		var result = PhaseDetector.Detect(Round(2, true, 0, [], Play(MapSide.T, team, Five(6, 90, (0, SiteA)))), Layout);

		Assert.Equal(found ? DemoBombSite.B : null, result.Phases?.Site);
		Assert.Equal(found, result.Reason is null);
	}

	[Fact]
	public void Sites_above_each_other_are_told_apart_by_height()
	{
		var layout = new MapLayout(MapName.Nuke, At(0f, 0f, -400f), At(0f, 100f, -770f), null, null);
		var play = Play(MapSide.T, Five(1, 90, (0, TSpawn), (30, At(0f, 50f, -765f))), Five(6, 90, (0, SiteA)));

		var phases = PhaseDetector.Detect(Round(2, true, 0, [], play), layout).Phases!;

		Assert.Equal(DemoBombSite.B, phases.Site);
		Assert.Contains(phases.Starts, s => s.Phase == PlayPhase.ExecuteB);
	}

	[Fact]
	public void A_plant_without_a_known_site_gives_a_reason_instead_of_phases()
	{
		var play = Play(MapSide.T, Five(1, 90, (0, SiteA)), Five(6, 90, (0, SiteB)), new PlayPlant(50f, 1, null, null));

		Assert.NotNull(PhaseDetector.Detect(Round(2, true, 0, [], play), Layout).Reason);
	}

	[Theory]
	[InlineData(true)]
	[InlineData(false)]
	public void The_defence_holds_rotates_and_retakes_only_when_it_comes_back(bool comesBack)
	{
		var defenders = new List<PlayerLine>
		{
			Player(1, 45, (0, SiteA)), Player(2, 45, (0, SiteA)),
			Player(3, 90, (0, SiteB), (46, At(3000f, 0f)), (60, comesBack ? SiteA : SiteB)),
			Player(4, 90, (0, SiteB), (60, comesBack ? SiteA : SiteB)),
			Player(5, 90, (0, SiteB))
		};
		var play = Play(
			MapSide.CT, defenders, Five(6, 90, (0, TSpawn), (40, SiteA)),
			new PlayPlant(50f, 6, DemoBombSite.A, SiteA), kills: [new PlayKill(44f, 6, 1), new PlayKill(65f, 3, 6)]);

		var phases = Detect(Round(2, true, 0, [], play));

		Assert.Equal(
			comesBack ? ["Hold 35", "Rotation 46", "Plant 50", "Retake 60"] : ["Hold 35", "Rotation 46", "Plant 50"], Names(phases));
	}

	[Fact]
	public void The_setup_comes_before_the_first_grenade_kill_and_phase()
	{
		var round = EntryOnA();
		var phases = Detect(round);

		Assert.Equal(10, PhaseDetector.SetupSecond(round.Play!, phases, null));
		Assert.Equal(4, PhaseDetector.SetupSecond(round.Play!, phases, 4.8f));
		Assert.Equal(6, PhaseDetector.SetupSecond(round.Play! with { Kills = [new PlayKill(7.5f, 1, 6)] }, phases, null));
		Assert.Equal(0, PhaseDetector.SetupSecond(round.Play! with { Kills = [new PlayKill(0.5f, 1, 6)] }, phases, null));
	}

	#endregion

	#region Private Methods

	private static RoundPhases Detect(SideRound round) => PhaseDetector.Detect(round, Layout).Phases!;

	private static List<string> Names(RoundPhases phases) => phases.Starts.Select(s => $"{s.Phase} {s.Second}").ToList();

	#endregion
}
