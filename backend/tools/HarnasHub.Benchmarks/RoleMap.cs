#region Usings

using System.Text.Json;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Benchmarks;

/// <summary>Roles of the players in the reference demos, which a demo itself doesn't carry. The file maps a SteamID64 to
/// a role name, or to an object with the keys <c>default</c>, <c>T</c>, <c>CT</c>, <c>Mirage</c>, <c>Mirage:CT</c>;
/// the most specific key wins. Empty values are ignored, so a half-filled template works.</summary>
public sealed class RoleMap
{
	#region Private Fields

	private const string DefaultKey = "default";
	private readonly Dictionary<long, Dictionary<string, TeamRole>> _roles;

	#endregion

	#region Constructors

	private RoleMap(Dictionary<long, Dictionary<string, TeamRole>> roles) => _roles = roles;

	#endregion

	#region Public Properties

	/// <summary>No roles: every player counts only towards the all-roles groups.</summary>
	public static RoleMap Empty { get; } = new([]);

	#endregion

	#region Public Methods

	/// <summary>Reads the file; a typo in a SteamID, key or role stops the run instead of silently dropping players.</summary>
	public static RoleMap Parse(string json)
	{
		var roles = new Dictionary<long, Dictionary<string, TeamRole>>();

		try
		{
			using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
			foreach (var player in document.RootElement.EnumerateObject())
			{
				if (!long.TryParse(player.Name, out var steamId))
				{
					throw new BenchmarkInputException($"Plik ról: „{player.Name}” to nie SteamID64.");
				}

				var entries = player.Value.ValueKind == JsonValueKind.Object
					? player.Value.EnumerateObject().Select(p => (Key: NormalizeKey(p.Name), Value: p.Value.GetString()))
					: [(Key: DefaultKey, Value: player.Value.GetString())];

				roles[steamId] = entries
					.Where(e => !string.IsNullOrWhiteSpace(e.Value))
					.ToDictionary(e => e.Key, e => ParseRole(e.Value!), StringComparer.OrdinalIgnoreCase);
			}
		}
		catch (Exception ex) when (ex is JsonException or InvalidOperationException or ArgumentException)
		{
			throw new BenchmarkInputException($"Plik ról ma zły format: {ex.Message}");
		}

		return new RoleMap(roles);
	}

	/// <summary>The player's role on this map and side, or null when the file doesn't say.</summary>
	public TeamRole? Resolve(long steamId64, MapName map, MapSide side)
	{
		if (!_roles.TryGetValue(steamId64, out var entries))
		{
			return null;
		}

		foreach (var key in new[] { $"{map}:{side}", $"{map}", $"{side}", DefaultKey })
		{
			if (entries.TryGetValue(key, out var role))
			{
				return role;
			}
		}

		return null;
	}

	#endregion

	#region Private Methods

	private static string NormalizeKey(string key)
	{
		var parts = key.Split(':');
		var known = string.Equals(key, DefaultKey, StringComparison.OrdinalIgnoreCase)
			|| (parts.Length == 1 && (IsName<MapName>(parts[0]) || IsName<MapSide>(parts[0])))
			|| (parts.Length == 2 && IsName<MapName>(parts[0]) && IsName<MapSide>(parts[1]));

		return known ? key : throw new BenchmarkInputException($"Plik ról: nieznany klucz „{key}”.");
	}

	private static TeamRole ParseRole(string value) =>
		IsName<TeamRole>(value)
			? Enum.Parse<TeamRole>(value, ignoreCase: true)
			: throw new BenchmarkInputException($"Plik ról: nieznana rola „{value}”. Dostępne: {string.Join(", ", Enum.GetNames<TeamRole>())}.");

	// Names only: Enum.TryParse would also accept numbers.
	private static bool IsName<T>(string value) where T : struct, Enum =>
		Enum.GetNames<T>().Contains(value, StringComparer.OrdinalIgnoreCase);

	#endregion
}
