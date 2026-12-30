#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Core.Enums;
using Xunit;
using static HarnasHub.Tests.Application.Features.BestPlays.PlayFactory;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

public class RoleAssignerTests
{
	#region Private Fields

	private static readonly RoundPhases OnA = new(DemoBombSite.A, 40, 45, [new PhaseStart(PlayPhase.ExecuteA, 40)]);

	#endregion

	#region Public Methods

	[Fact]
	public void The_attack_has_an_entry_a_support_an_awp_and_a_lurker()
	{
		var play = Play(MapSide.T,
			[
				Player(1, 90, (0, TSpawn), (47, SiteA)),
				Player(2, 90, (0, TSpawn), (43, SiteA)),
				Player(3, 90, awp: true, (0, TSpawn), (41, SiteA)),
				Player(4, 90, (0, TSpawn), (10, SiteB)),
				Player(5, 90, (0, TSpawn), (44, SiteA))
			],
			Five(6, 90, (0, SiteA)));

		var roles = RoleAssigner.Assign(play, OnA, Layout, 10, [Throw(0f, 41f, thrower: 1)]);

		Assert.Equal(["Wejście 2", "Drugie wejście 5", "Wsparcie 1", "AWP 3", "Lurk 4"], Names(roles));
		Assert.Equal([1, 2, 3, 4, 5], roles.Select(r => r.Slot));
		Assert.Equal(
			[TeamRole.EntryFragger, TeamRole.Rifler, TeamRole.Support, TeamRole.AWPer, TeamRole.Lurker], roles.Select(r => r.SuggestedRole));
	}

	[Fact]
	public void Ties_go_to_the_lower_number_and_repeated_labels_are_numbered()
	{
		var play = Play(MapSide.T, Five(1, 90, (0, TSpawn), (45, SiteA)), Five(6, 90, (0, SiteA)));

		Assert.Equal(
			["Wejście 1", "Drugie wejście 2", "Strzelec 1 3", "Strzelec 2 4", "Strzelec 3 5"],
			Names(RoleAssigner.Assign(play, OnA, Layout, 10, [])));
	}

	[Fact]
	public void The_defence_is_named_after_where_it_stood_and_who_came_over()
	{
		var play = Play(MapSide.CT,
			[
				Player(1, 90, (0, SiteB)), Player(2, 90, (0, SiteB), (50, SiteA)), Player(3, 90, (0, SiteA)),
				Player(4, 90, (0, Mid)), Player(5, 90, awp: true, (0, SiteA))
			],
			Five(6, 90, (0, TSpawn), (45, SiteA)));

		Assert.Equal(
			["Obrona A 3", "Mid 4", "Obrona B 1", "Rotacja 2", "AWP 5"], Names(RoleAssigner.Assign(play, OnA, Layout, 15, [])));
	}

	#endregion

	#region Private Methods

	private static List<string> Names(IReadOnlyList<PlayerRole> roles) => roles.Select(r => $"{r.Label} {r.PlayerId}").ToList();

	#endregion
}
