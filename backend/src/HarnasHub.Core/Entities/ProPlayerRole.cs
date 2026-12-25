#region Usings

using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Core.Entities;

/// <summary>The role of a pro player, identified only by the keyed hash of their SteamID.</summary>
public class ProPlayerRole
{
	#region Public Properties

	/// <summary>Primary key.</summary>
	public Guid Id { get; set; }

	/// <summary>Keyed hash of the player's SteamID64.</summary>
	public long PlayerKey { get; set; }

	/// <summary>Where the role applies: <c>default</c>, <c>T</c>, <c>CT</c>, a map name or <c>Map:Side</c>.</summary>
	public string Scope { get; set; } = string.Empty;

	/// <summary>The role.</summary>
	public TeamRole Role { get; set; }

	#endregion
}
