#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

/// <summary>Rounds on a made-up map: A at (0, 0), B at (5000, 0), mid at (2500, 2500), the CT spawn at (0, 3000) and the
/// T spawn at (2500, 6000). Only the mid point has a named zone.</summary>
internal static class PlayFactory
{
	#region Public Fields

	public static readonly RoundState Even = new(
		MapName.Mirage, 5, 5, 20000, 20000, 5, 5, 2, 500, 500, 10f, null, BuyType.Full, BuyType.Full);

	public static readonly IRoundChance EvenOdds = new FlatChance();

	public static readonly Spot SiteA = At(0f, 0f);
	public static readonly Spot SiteB = At(5000f, 0f);
	public static readonly Spot Mid = At(2500f, 2500f);
	public static readonly Spot TSpawn = At(2500f, 6000f);

	public static readonly MapLayout Layout = new(MapName.Mirage, SiteA, SiteB, Mid, At(0f, 3000f));

	public static readonly DemoThrowLineup Lineup = new(1f, 2f, 3f, -10f, 90f, 0f, true, false);

	#endregion

	#region Public Methods

	public static Spot At(float x, float y = 0f, float z = 0f) =>
		x == 2500f && y == 2500f ? new Spot(x, y, z, 0.575f, 0.443f) : new Spot(x, y, z, 0.97f, 0.97f);

	/// <summary>A grenade landing at (<paramref name="landX"/>, 0), thrown from 2000 units away.</summary>
	public static PlayThrow Throw(
		float landX, float second = 10f, GrenadeType type = GrenadeType.Smoke, DemoThrowLineup? lineup = null, int id = 0,
		int? damage = null, int? enemies = null, int? mates = null, long thrower = 1) =>
		new(id, type, thrower, second, second + 2f, At(landX), At(landX, 2000f), lineup, null, Even, null, enemies, mates, damage, null);

	/// <summary>Round <paramref name="number"/> of a series that only feeds the grenade ranking.</summary>
	public static SideRound Round(int number, bool won, int series, IReadOnlyList<PlayThrow> throws, RoundPlay? play = null) =>
		new($"match-{series}", $"series-{series}", number, won, throws, play);

	/// <summary><paramref name="count"/> rounds spread over <paramref name="series"/> series.</summary>
	public static IEnumerable<SideRound> Rounds(int count, int series, bool won, float landX, int firstNumber = 1) =>
		Enumerable.Range(0, count).Select(i => Round(firstNumber + i, won, i % series, [Throw(landX, lineup: Lineup)]));

	/// <summary>A player standing at each spot from its second on, alive for <paramref name="alive"/> seconds.</summary>
	public static PlayerLine Player(long id, int alive, params (int From, Spot At)[] moves) => Player(id, alive, false, moves);

	public static PlayerLine Player(long id, int alive, bool awp, params (int From, Spot At)[] moves) =>
		new(id, awp, [Track(2, id, alive, moves)]);

	/// <summary>The same as stored in a timeline.</summary>
	public static DemoPlayerTrack Track(int round, long id, int alive, params (int From, Spot At)[] moves)
	{
		var spots = Enumerable.Range(0, alive).Select(second => moves.Last(m => m.From <= second).At).ToList();
		return new DemoPlayerTrack(
			round, id, MapSide.T, 0,
			spots.SelectMany(s => new[] { (int)s.X, (int)s.Y, (int)s.Z }).ToList(),
			spots.SelectMany(s => new[] { s.RadarX, s.RadarY }).ToList(),
			spots.Select(_ => 100).ToList(),
			[]);
	}

	/// <summary>Five players with the same moves.</summary>
	public static List<PlayerLine> Five(long firstId, int alive, params (int From, Spot At)[] moves) =>
		Enumerable.Range(0, 5).Select(i => Player(firstId + i, alive, moves)).ToList();

	/// <summary>A round of <paramref name="side"/> lasting <paramref name="duration"/> seconds.</summary>
	public static RoundPlay Play(
		MapSide side,
		IReadOnlyList<PlayerLine> team,
		IReadOnlyList<PlayerLine> enemies,
		PlayPlant? plant = null,
		IReadOnlyList<LandedThrow>? terroristThrows = null,
		IReadOnlyList<PlayKill>? kills = null,
		float duration = 90f) =>
		new(Guid.Empty, DateTime.UnixEpoch, side, Even, BuyType.Full, BuyType.Full, duration, DemoRoundEndReason.Elimination,
			team, enemies, terroristThrows ?? [], kills ?? [], plant);

	/// <summary>The T side waits in its spawn, enters A at 40 with a smoke at 38, plants at 50 and wins at 90.</summary>
	public static SideRound EntryOnA(int number = 2, int series = 0, bool won = true, int entry = 40) => Round(
		number, won, series,
		[Throw(0f, entry - 2, lineup: Lineup, id: number)],
		Play(
			MapSide.T,
			Five(1, 90, (0, TSpawn), (entry, SiteA)),
			Five(6, 90, (0, At(0f, 3000f))),
			new PlayPlant(entry + 10, 2, DemoBombSite.A, SiteA),
			[new LandedThrow(entry - 2, SiteA)]));

	#endregion

	#region Private Types

	private sealed class FlatChance : IRoundChance
	{
		public ChanceSource Source => ChanceSource.Table;

		public double Terrorist(RoundState state, string seriesKey) => 0.5;
	}

	#endregion
}
