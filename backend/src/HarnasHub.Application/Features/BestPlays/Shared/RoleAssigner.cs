#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.BestPlays.Shared;

/// <summary>What a player did in the round, in the order of the slots.</summary>
public enum PlayRole
{
	Entry = 0,
	SecondEntry = 1,
	Support = 2,
	Awp = 3,
	Lurk = 4,
	Rifler = 5,
	HoldA = 6,
	HoldMid = 7,
	HoldB = 8,
	Hold = 9,
	Rotation = 10,
	HoldAwp = 11
}

/// <summary>A player's place in the tactic.</summary>
public record PlayerRole(long PlayerId, int Slot, PlayRole Role, string Label, TeamRole SuggestedRole);

/// <summary>Names the five players of a round by what they did in it.</summary>
public static class RoleAssigner
{
	#region Public Methods

	/// <summary>The players in slot order, 1 to 5. <paramref name="entryThrows"/> are the grenades that matter thrown during
	/// the entry. Every tie goes to the lower player number.</summary>
	public static IReadOnlyList<PlayerRole> Assign(
		RoundPlay play, RoundPhases phases, MapLayout layout, int setupSecond, IReadOnlyList<PlayThrow> entryThrows)
	{
		var roles = play.Side == MapSide.T
			? Terrorists(play, phases, layout, entryThrows)
			: CounterTerrorists(play, phases, layout, setupSecond);

		return roles
			.GroupBy(r => r.Role)
			.OrderBy(g => g.Key)
			.SelectMany(g =>
			{
				var players = g.OrderBy(r => r.Id).ToList();
				return players.Select((r, i) => (r.Id, r.Role, Label: players.Count == 1 ? Label(r.Role) : $"{Label(r.Role)} {i + 1}"));
			})
			.Select((r, i) => new PlayerRole(r.Id, i + 1, r.Role, r.Label, Suggested(r.Role)))
			.ToList();
	}

	#endregion

	#region Private Methods

	private static List<(long Id, PlayRole Role)> Terrorists(
		RoundPlay play, RoundPhases phases, MapLayout layout, IReadOnlyList<PlayThrow> entryThrows)
	{
		var roles = play.Team.Where(p => p.HasAwp).Select(p => (p.Id, Role: PlayRole.Awp)).ToList();
		IEnumerable<PlayerLine> Left() => play.Team.Where(p => roles.All(r => r.Id != p.Id));

		var target = layout.Site(phases.Site)!;
		var targetArea = layout.Area(target);
		var lurk = Left()
			.Select(p => (p.Id, At: p.At(phases.Entry)))
			.Where(x => x.At is not null
				&& x.At.DistanceTo(target) > BestPlaysRules.LurkDistance
				&& layout.Area(x.At) is { } area
				&& area != targetArea)
			.OrderByDescending(x => x.At!.DistanceTo(target))
			.ThenBy(x => x.Id)
			.FirstOrDefault();
		if (lurk.At is not null)
		{
			roles.Add((lurk.Id, PlayRole.Lurk));
		}

		var arrivals = play.Team
			.Select(p => (p.Id, Second: Arrival(p, phases, layout)))
			.Where(x => x.Second is not null)
			.OrderBy(x => x.Second)
			.ThenBy(x => x.Id)
			.Select(x => x.Id)
			.ToList();
		if (Next() is { } entry)
		{
			roles.Add((entry, PlayRole.Entry));
		}

		var support = Left()
			.Select(p => (p.Id, Count: entryThrows.Count(t => t.ThrowerId == p.Id)))
			.Where(x => x.Count > 0)
			.OrderByDescending(x => x.Count)
			.ThenBy(x => x.Id)
			.FirstOrDefault();
		if (support.Count > 0)
		{
			roles.Add((support.Id, PlayRole.Support));
		}

		if (Next() is { } second)
		{
			roles.Add((second, PlayRole.SecondEntry));
		}

		roles.AddRange(Left().Select(p => (p.Id, PlayRole.Rifler)).ToList());
		return roles;

		long? Next() => arrivals.Where(id => roles.All(r => r.Id != id)).Select(id => (long?)id).FirstOrDefault();
	}

	private static List<(long Id, PlayRole Role)> CounterTerrorists(
		RoundPlay play, RoundPhases phases, MapLayout layout, int setupSecond)
	{
		var rotation = PhaseDetector
			.Rotation(play.Team.Where(p => !p.HasAwp), layout, phases.Site, phases.EntryStart, (int)play.Duration)?.PlayerId;

		return play.Team
			.Select(p => (p.Id, p.HasAwp ? PlayRole.HoldAwp
				: p.Id == rotation ? PlayRole.Rotation
				: p.At(setupSecond) is not { } at ? PlayRole.Hold
				: layout.Area(at) switch
				{
					MapArea.A => PlayRole.HoldA,
					MapArea.B => PlayRole.HoldB,
					MapArea.Mid => PlayRole.HoldMid,
					_ => PlayRole.Hold
				}))
			.ToList();
	}

	private static int? Arrival(PlayerLine player, RoundPhases phases, MapLayout layout) =>
		FirstSecond(player, phases.EntryStart,
			s => phases.Reached ? layout.OnSite(s, phases.Site) : layout.NearSite(s, phases.Site));

	private static int? FirstSecond(PlayerLine player, int from, Func<Spot, bool> where)
	{
		for (var second = from; second <= player.LastSecond; second++)
		{
			if (player.At(second) is { } spot && where(spot))
			{
				return second;
			}
		}

		return null;
	}

	private static string Label(PlayRole role) => role switch
	{
		PlayRole.Entry => "Wejście",
		PlayRole.SecondEntry => "Drugie wejście",
		PlayRole.Support => "Wsparcie",
		PlayRole.Awp or PlayRole.HoldAwp => "AWP",
		PlayRole.Lurk => "Lurk",
		PlayRole.HoldA => "Obrona A",
		PlayRole.HoldMid => "Mid",
		PlayRole.HoldB => "Obrona B",
		PlayRole.Hold => "Obrona",
		PlayRole.Rotation => "Rotacja",
		_ => "Strzelec"
	};

	private static TeamRole Suggested(PlayRole role) => role switch
	{
		PlayRole.Entry => TeamRole.EntryFragger,
		PlayRole.Support => TeamRole.Support,
		PlayRole.Awp or PlayRole.HoldAwp => TeamRole.AWPer,
		PlayRole.Lurk => TeamRole.Lurker,
		_ => TeamRole.Rifler
	};

	#endregion
}
