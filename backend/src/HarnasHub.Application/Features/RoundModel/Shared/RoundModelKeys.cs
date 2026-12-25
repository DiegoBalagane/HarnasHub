#region Usings

using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Analysis;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>Identifies a game and its players from a full, not yet anonymised timeline. Our own matches and pro demos must
/// both use these, so the same game is recognised in either source.</summary>
public static class RoundModelKeys
{
	#region Private Fields

	private const int MatchPlayers = 10;

	#endregion

	#region Public Methods

	/// <summary>Hash of the map, the round winners and every kill's second and weapon; independent of SteamIDs and names.</summary>
	public static string GameSignature(DemoTimeline timeline)
	{
		var text = new StringBuilder(timeline.RawMapName ?? timeline.MapName?.ToString() ?? string.Empty);
		foreach (var round in timeline.Rounds.OrderBy(r => r.Number))
		{
			text.Append(CultureInfo.InvariantCulture, $"|r{round.Number}:{round.WinnerSide}");
		}

		var kills = timeline.Kills
			.Select(k => (k.RoundNumber, Second: (int)MathF.Round(k.SecondsIntoRound), k.Weapon))
			.OrderBy(k => k.RoundNumber)
			.ThenBy(k => k.Second)
			.ThenBy(k => k.Weapon, StringComparer.Ordinal);
		foreach (var (round, second, weapon) in kills)
		{
			text.Append(CultureInfo.InvariantCulture, $"|k{round}:{second}:{weapon}");
		}

		return Hash(text.ToString());
	}

	/// <summary>Hash of the ten SteamIDs of the first full round (every listed player when no round is full).</summary>
	public static string SeriesKey(DemoTimeline timeline)
	{
		var rounds = RoundParticipants.Filter(timeline).Rounds.OrderBy(r => r.Number).ToList();
		var players = rounds
			.Select(r => r.TerroristSteamIds.Concat(r.CounterTerroristSteamIds).Where(id => id != 0).Distinct().ToList())
			.FirstOrDefault(ids => ids.Count == MatchPlayers)
			?? rounds.SelectMany(r => r.TerroristSteamIds.Concat(r.CounterTerroristSteamIds)).Where(id => id != 0).Distinct().ToList();

		return Hash(string.Join(',', players.Order()));
	}

	#endregion

	#region Private Methods

	private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

	#endregion
}
