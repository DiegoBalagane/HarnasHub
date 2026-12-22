#region Usings

using System.Text.Json;
using HarnasHub.Application.Abstractions;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>Keeps the generated report of a match as one JSON object in storage, so it is paid for only once.</summary>
public static class AiInsightStore
{
	#region Public Methods

	/// <summary>Storage key of a match's report.</summary>
	public static string Key(Guid matchResultId) => $"matches/{matchResultId}/ai-insights.json";

	/// <summary>The stored report, or null when there is none or it can't be read.</summary>
	public static async Task<StoredAiReport?> TryLoadAsync(IFileStorage fileStorage, Guid matchResultId, CancellationToken cancellationToken)
	{
		try
		{
			await using var stream = await fileStorage.OpenReadAsync(Key(matchResultId), cancellationToken);
			return await JsonSerializer.DeserializeAsync<StoredAiReport>(stream, JsonSerializerOptions.Web, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return null;
		}
	}

	/// <summary>Writes or overwrites the report of a match.</summary>
	public static async Task SaveAsync(IFileStorage fileStorage, Guid matchResultId, StoredAiReport report, CancellationToken cancellationToken)
	{
		using var buffer = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(report, JsonSerializerOptions.Web));
		await fileStorage.UploadAsync(Key(matchResultId), buffer, "application/json", cancellationToken);
	}

	#endregion
}

/// <summary>A report as stored: players by SteamID64 only, names are resolved when it is read.</summary>
public record StoredAiReport(
	string Fingerprint,
	DateTime GeneratedAtUtc,
	int RejectedCount,
	IReadOnlyList<StoredAiFinding> Findings);

/// <summary>One verified finding as stored.</summary>
public record StoredAiFinding(
	long SteamId64,
	string Type,
	string Text,
	IReadOnlyList<AiEvidenceDto> Metrics,
	IReadOnlyList<int> Rounds,
	string Confidence);
