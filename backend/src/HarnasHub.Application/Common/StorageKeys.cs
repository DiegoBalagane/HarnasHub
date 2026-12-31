#region Usings

using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

#endregion

namespace HarnasHub.Application.Common;

/// <summary>Prefixes and exact shapes of the object keys a presigned upload hands out; a key sent by a client is accepted
/// only in this shape, so no request can address (and read or delete) any other object in the bucket.</summary>
public static partial class StorageKeys
{
	#region Public Fields

	/// <summary>Prefix of uploaded demos, without the trailing slash.</summary>
	public const string DemoPrefix = "demos";

	/// <summary>Prefix of analysis board backgrounds, without the trailing slash.</summary>
	public const string BoardImagePrefix = "analysis-boards";

	/// <summary>Prefix of grenade videos and their posters, without the trailing slash.</summary>
	public const string NadeVideoPrefix = "nade-videos";

	/// <summary>Prefix of voice recordings, without the trailing slash.</summary>
	public const string VoicePrefix = "voice";

	#endregion

	#region Public Methods

	/// <summary>Whether <paramref name="key"/> is the key of an uploaded demo.</summary>
	public static bool IsDemo(string? key) => key is not null && DemoKey().IsMatch(key);

	/// <summary>Whether <paramref name="key"/> is the key of an uploaded board background.</summary>
	public static bool IsBoardImage(string? key) => key is not null && BoardImageKey().IsMatch(key);

	/// <summary>Key of a grenade video. Built by the server only; a client never names it.</summary>
	public static string NadeVideo(Guid videoId) => $"{NadeVideoPrefix}/{videoId:N}.mp4";

	/// <summary>Key of the poster belonging to <see cref="NadeVideo"/>.</summary>
	public static string NadePoster(Guid videoId) => $"{NadeVideoPrefix}/{videoId:N}.jpg";

	/// <summary>What every object of one voice recording starts with.</summary>
	public static string VoiceRecordingPrefix(Guid recordingId) => $"{VoicePrefix}/{recordingId:N}/";

	/// <summary>What every object of one voice track starts with: its segments and its finished file.</summary>
	public static string VoiceTrackPrefix(Guid recordingId, Guid trackId) => $"{VoiceRecordingPrefix(recordingId)}{trackId:N}";

	/// <summary>Prefix of the segments a running recording leaves behind for one track.</summary>
	public static string VoiceSegmentPrefix(Guid recordingId, Guid trackId) => $"{VoiceTrackPrefix(recordingId, trackId)}/";

	/// <summary>Key of one segment; the keys sort in recording order.</summary>
	public static string VoiceSegment(Guid recordingId, Guid trackId, int number) => $"{VoiceSegmentPrefix(recordingId, trackId)}{number:D5}.part";

	/// <summary>Key of the finished file of one voice track.</summary>
	public static string VoiceTrack(Guid recordingId, Guid trackId) => $"{VoiceTrackPrefix(recordingId, trackId)}.ogg";

	/// <summary>Key of a match's key moments approval.</summary>
	public static string KeyMomentsApproval(Guid matchResultId) => $"matches/{matchResultId}/key-moments.json";

	/// <summary>Key of the list of coach findings shared with the players of a match.</summary>
	public static string SharedCoachNotes(Guid matchResultId) => $"matches/{matchResultId}/shared-notes.json";

	/// <summary>Key of a match report written by a removed feature; still needed to delete it with its match.</summary>
	public static string RetiredMatchReport(Guid matchResultId) => $"matches/{matchResultId}/ai-insights.json";

	/// <summary>Key of an opponent summary written by a removed feature; the name is hashed, so it is always a safe path.</summary>
	public static string RetiredOpponentSummary(string opponentKey) =>
		$"opponents/ai-summary/{Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(opponentKey)))}.json";

	#endregion

	#region Private Methods

	[GeneratedRegex(@"\Ademos/[0-9a-f]{32}\z")]
	private static partial Regex DemoKey();

	[GeneratedRegex(@"\Aanalysis-boards/[0-9a-f]{32}\z")]
	private static partial Regex BoardImageKey();

	#endregion
}
