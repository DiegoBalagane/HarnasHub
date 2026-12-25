namespace HarnasHub.Application.Abstractions;

/// <summary>Turns a pro player's SteamID64 into a keyed hash, so the same player is linked across demos without storing
/// who they are. The secret lives in object storage, apart from the database.</summary>
public interface IPlayerKeyProvider
{
	#region Public Methods

	/// <summary>The hash function, or null when the secret is confirmed missing and <paramref name="allowCreate"/> is false.
	/// Throws when the storage can't answer, so a new secret is never created by mistake.</summary>
	Task<Func<long, long>?> GetHasherAsync(bool allowCreate, CancellationToken cancellationToken);

	#endregion
}
