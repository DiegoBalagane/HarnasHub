#region Usings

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

	#endregion

	#region Public Methods

	/// <summary>Whether <paramref name="key"/> is the key of an uploaded demo.</summary>
	public static bool IsDemo(string? key) => key is not null && DemoKey().IsMatch(key);

	/// <summary>Whether <paramref name="key"/> is the key of an uploaded board background.</summary>
	public static bool IsBoardImage(string? key) => key is not null && BoardImageKey().IsMatch(key);

	#endregion

	#region Private Methods

	[GeneratedRegex(@"\Ademos/[0-9a-f]{32}\z")]
	private static partial Regex DemoKey();

	[GeneratedRegex(@"\Aanalysis-boards/[0-9a-f]{32}\z")]
	private static partial Regex BoardImageKey();

	#endregion
}
