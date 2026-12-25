namespace HarnasHub.Application.Features.Roster.Shared;

/// <summary>What counts as a SteamID64 of an individual Steam account.</summary>
public static class SteamId64Format
{
	#region Public Fields

	/// <summary>Number of digits of a SteamID64.</summary>
	public const int Length = 17;

	/// <summary>Lowest individual account id.</summary>
	public const ulong Min = 76561197960265728;

	/// <summary>Highest individual account id.</summary>
	public const ulong Max = 76561202255233023;

	#endregion

	#region Public Methods

	/// <summary>True for exactly 17 ASCII digits.</summary>
	public static bool HasValidShape(string value) => value.Length == Length && value.All(char.IsAsciiDigit);

	/// <summary>True when the digits also fall in the individual-account range.</summary>
	public static bool IsValid(string value) =>
		HasValidShape(value) && ulong.TryParse(value, out var parsed) && parsed is >= Min and <= Max;

	#endregion
}
