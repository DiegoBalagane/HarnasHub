#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.BestPlays.Shared;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.RoundModel;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Tests.Application.Features.BestPlays;

/// <summary>Side rounds, throws and a flat round chance for the ranking tests.</summary>
internal static class PlayFactory
{
	#region Public Fields

	public static readonly RoundState Even = new(
		MapName.Mirage, 5, 5, 20000, 20000, 5, 5, 2, 500, 500, 10f, null, BuyType.Full, BuyType.Full);

	public static readonly IRoundChance EvenOdds = new FlatChance();

	#endregion

	#region Public Methods

	public static Spot At(float x, float y = 0f, float z = 0f) => new(x, y, z, 0.5f, 0.5f);

	public static PlayThrow Throw(
		float landX, float second = 10f, GrenadeType type = GrenadeType.Smoke, DemoThrowLineup? lineup = null, int id = 0,
		int? damage = null) =>
		new(id, type, second, At(landX), At(landX, 2000f), lineup, Even, null, null, null, damage);

	/// <summary>Round <paramref name="number"/> of a series; without a window it only feeds the grenade ranking.</summary>
	public static SideRound Round(
		int number, bool won, int series, IReadOnlyList<PlayThrow> throws, PlayWindow? window = null, string? site = null) =>
		new($"match-{series}", $"series-{series}", number, won, throws, window, false, site);

	/// <summary><paramref name="count"/> rounds spread over <paramref name="series"/> series.</summary>
	public static IEnumerable<SideRound> Rounds(int count, int series, bool won, float landX, int firstNumber = 1) =>
		Enumerable.Range(0, count).Select(i => Round(firstNumber + i, won, i % series, [Throw(landX)]));

	#endregion

	#region Private Types

	private sealed class FlatChance : IRoundChance
	{
		public ChanceSource Source => ChanceSource.Table;

		public double Terrorist(RoundState state, string seriesKey) => 0.5;
	}

	#endregion
}
