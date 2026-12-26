#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Infrastructure.Demos;

/// <summary>Name, damage and death positions of one player, gathered while a demo is being read; converted to the immutable
/// <c>DemoPlayerStats</c> once the whole file has been parsed.</summary>
internal sealed class DemoPlayerAccumulator(ulong steamId64, string playerName)
{
	#region Public Properties

	public ulong SteamId64 { get; } = steamId64;
	public string PlayerName { get; } = playerName;
	public int DamageDealt { get; set; }
	public int UtilityDamage { get; set; }
	public List<(float WorldX, float WorldY, MapSide Side)> RawDeathPositions { get; } = [];

	#endregion
}
