#region Usings

using System.Text.Json;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.Shared;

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

	/// <summary>Every filled-in role as (player id, scope key, role).</summary>
	public IEnumerable<(long PlayerId, string Scope, TeamRole Role)> Entries =>
		_roles.SelectMany(p => p.Value.Select(e => (p.Key, e.Key, e.Value)));

	#endregion

	#region Public Methods

	/// <summary>Reads the file; a typo in a SteamID, key or role stops the run instead of silently dropping players.
	/// Errors give the place in the file and never quote it, because it holds SteamIDs and nicks.</summary>
	public static RoleMap Parse(string json)
	{
		var roles = new Dictionary<long, Dictionary<string, TeamRole>>();
		var number = 0;

		try
		{
			using var document = JsonDocument.Parse(json, new JsonDocumentOptions { CommentHandling = JsonCommentHandling.Skip, AllowTrailingCommas = true });
			foreach (var player in document.RootElement.EnumerateObject())
			{
				number++;
				if (!long.TryParse(player.Name, out var steamId))
				{
					throw new RoleFileException($"Plik ról: wpis nr {number} nie zaczyna się od SteamID64.");
				}

				var entries = player.Value.ValueKind == JsonValueKind.Object
					? player.Value.EnumerateObject().Select(p => (Key: NormalizeKey(p.Name, number), Value: p.Value.GetString()))
					: [(Key: DefaultKey, Value: player.Value.GetString())];

				roles[steamId] = entries
					.Where(e => !string.IsNullOrWhiteSpace(e.Value))
					.ToDictionary(e => e.Key, e => ParseRole(e.Value!, number), StringComparer.OrdinalIgnoreCase);
			}
		}
		catch (JsonException ex)
		{
			throw new RoleFileException($"Plik ról to nie jest poprawny JSON (wiersz {ex.LineNumber + 1}).");
		}
		catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
		{
			throw new RoleFileException(number == 0
				? "Plik ról ma zły format: potrzebny jest obiekt z SteamID64 graczy."
				: $"Plik ról: wpis nr {number} ma zły format albo powtórzony klucz.");
		}

		return new RoleMap(roles);
	}

	/// <summary>A map built from entries that were already checked, e.g. read from the database.</summary>
	public static RoleMap FromEntries(IEnumerable<(long PlayerId, string Scope, TeamRole Role)> entries) =>
		new(entries.GroupBy(e => e.PlayerId).ToDictionary(
			g => g.Key,
			g => g.ToDictionary(e => e.Scope, e => e.Role, StringComparer.OrdinalIgnoreCase)));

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

	private static string NormalizeKey(string key, int number)
	{
		var parts = key.Split(':');
		var known = string.Equals(key, DefaultKey, StringComparison.OrdinalIgnoreCase)
			|| (parts.Length == 1 && (IsName<MapName>(parts[0]) || IsName<MapSide>(parts[0])))
			|| (parts.Length == 2 && IsName<MapName>(parts[0]) && IsName<MapSide>(parts[1]));

		if (!known)
		{
			throw new RoleFileException($"Plik ról: wpis nr {number} ma nieznany klucz. Dostępne: default, T, CT, mapa albo mapa:strona, np. Mirage:CT.");
		}

		// The stored spelling is the enum's own, whatever the file used.
		return string.Equals(key, DefaultKey, StringComparison.OrdinalIgnoreCase)
			? DefaultKey
			: string.Join(':', parts.Select(part => IsName<MapName>(part)
				? Enum.Parse<MapName>(part, ignoreCase: true).ToString()
				: Enum.Parse<MapSide>(part, ignoreCase: true).ToString()));
	}

	private static TeamRole ParseRole(string value, int number) =>
		IsName<TeamRole>(value)
			? Enum.Parse<TeamRole>(value, ignoreCase: true)
			: throw new RoleFileException($"Plik ról: wpis nr {number} ma nieznaną rolę. Dostępne: {string.Join(", ", Enum.GetNames<TeamRole>())}.");

	// Names only: Enum.TryParse would also accept numbers.
	private static bool IsName<T>(string value) where T : struct, Enum =>
		Enum.GetNames<T>().Contains(value, StringComparer.OrdinalIgnoreCase);

	#endregion
}
