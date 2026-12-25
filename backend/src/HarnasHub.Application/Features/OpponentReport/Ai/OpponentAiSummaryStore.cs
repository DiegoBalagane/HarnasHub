#region Usings

using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.OpponentReport.Shared;

#endregion

namespace HarnasHub.Application.Features.OpponentReport.Ai;

/// <summary>Keeps the generated summary of an opponent as one JSON object in storage, so it is paid for only once.</summary>
public static class OpponentAiSummaryStore
{
	#region Public Methods

	/// <summary>Storage key of an opponent's summary; the name is hashed, so it is always a safe path.</summary>
	public static string Key(string opponentKey) => $"opponents/ai-summary/{Hash(opponentKey)}.json";

	/// <summary>Changes whenever the data sent to the model or the prompt version does.</summary>
	public static string Fingerprint(AiOpponentInput input, string promptVersion) =>
		Hash($"{promptVersion}\n{JsonSerializer.Serialize(input, JsonSerializerOptions.Web)}");

	/// <summary>The stored summary, or null when there is none or it can't be read.</summary>
	public static async Task<StoredOpponentSummary?> TryLoadAsync(IFileStorage fileStorage, string opponentKey, CancellationToken cancellationToken)
	{
		try
		{
			await using var stream = await fileStorage.OpenReadAsync(Key(opponentKey), cancellationToken);
			return await JsonSerializer.DeserializeAsync<StoredOpponentSummary>(stream, JsonSerializerOptions.Web, cancellationToken);
		}
		catch (Exception ex) when (ex is not OperationCanceledException)
		{
			return null;
		}
	}

	/// <summary>Writes or overwrites the summary of an opponent.</summary>
	public static async Task SaveAsync(
		IFileStorage fileStorage, string opponentKey, StoredOpponentSummary summary, CancellationToken cancellationToken)
	{
		using var buffer = new MemoryStream(JsonSerializer.SerializeToUtf8Bytes(summary, JsonSerializerOptions.Web));
		await fileStorage.UploadAsync(Key(opponentKey), buffer, "application/json", cancellationToken);
	}

	#endregion

	#region Private Methods

	private static string Hash(string value) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(value)));

	#endregion
}

/// <summary>A summary as stored: team-level text and numbers, no player data.</summary>
public record StoredOpponentSummary(string Fingerprint, DateTime GeneratedAtUtc, List<OpponentAiPointDto> Points);
