#region Usings

using System.Text.Json;
using System.Text.Json.Serialization;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Metrics;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

/// <summary>The stored form of one demo's metrics: players appear only as keyed hashes.</summary>
public static class ProMetricsJson
{
	#region Private Fields

	private static readonly JsonSerializerOptions Options = new()
	{
		DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull
	};

	#endregion

	#region Public Methods

	/// <summary>Serializes <paramref name="metrics"/>, replacing every SteamID with <paramref name="hash"/> of it and
	/// dropping names.</summary>
	public static string Serialize(MatchPlayerMetrics metrics, Func<long, long> hash) => JsonSerializer.Serialize(
		metrics.Players
			.Select(p => new StoredPlayer(hash(p.SteamId64), p.Metrics
				.Select(m => new StoredMetric(m.Id, m.Side, m.Variant, m.Numerator, m.SampleSize, m.Collected, m.ZoneCounts))
				.ToList()))
			.ToList(),
		Options);

	/// <summary>The metrics of one stored demo; the player id is the keyed hash and names are empty.</summary>
	public static MatchPlayerMetrics Deserialize(MapName? map, string json) => new(
		map,
		(JsonSerializer.Deserialize<List<StoredPlayer>>(json, Options) ?? [])
			.Select(p => new PlayerMetrics(p.Player, string.Empty, p.Metrics
				.Select(m => new PlayerMetric(m.Id, m.Side, m.Variant, m.N, m.S, m.C) { ZoneCounts = m.Zones })
				.ToList()))
			.ToList());

	#endregion

	#region Private Types

	private sealed record StoredPlayer(long Player, List<StoredMetric> Metrics);

	private sealed record StoredMetric(
		PlayerMetricId Id, MapSide Side, string? Variant, int N, int S, bool C, IReadOnlyDictionary<string, int>? Zones);

	#endregion
}
