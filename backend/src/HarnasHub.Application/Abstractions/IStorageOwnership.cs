namespace HarnasHub.Application.Abstractions;

/// <summary>Whether the file bucket is provably this environment's own, which every clean-up depends on.</summary>
public enum StorageOwnershipState
{
	/// <summary>No bucket is configured.</summary>
	NotConfigured,

	/// <summary>Only this database uses the bucket.</summary>
	Owned,

	/// <summary>Another database has registered itself in the bucket.</summary>
	SharedBucket,

	/// <summary>The bucket was never marked and holds match files this database does not know.</summary>
	UnknownFiles,

	/// <summary>The database went back in time, so files added since its backup look unused.</summary>
	RestoredDatabase,

	/// <summary>The marker or the database identity could not be read.</summary>
	Unverified
}

/// <summary>Guards the bucket against being cleaned by an environment whose database does not describe its content.</summary>
public interface IStorageOwnership
{
	#region Public Methods

	/// <summary>Registers this database in the bucket and tells whether it may delete from it; never throws for a failing
	/// store, that is <see cref="StorageOwnershipState.Unverified"/>.</summary>
	Task<StorageOwnershipState> CheckAsync(CancellationToken cancellationToken);

	/// <summary>A manager's decision that the bucket belongs to this environment: drops every other registration. An
	/// environment that is still running registers again and blocks both.</summary>
	Task<StorageOwnershipState> ClaimAsync(CancellationToken cancellationToken);

	#endregion
}

/// <summary>Log wording for <see cref="StorageOwnershipState"/>.</summary>
public static class StorageOwnershipStates
{
	#region Public Methods

	/// <summary>Why deleting is on hold, for the server log.</summary>
	public static string Describe(this StorageOwnershipState state) => state switch
	{
		StorageOwnershipState.SharedBucket => "z tego samego magazynu korzysta inna baza (inne środowisko). Ustaw osobny magazyn (S3__BucketName).",
		StorageOwnershipState.UnknownFiles => "w magazynie są pliki meczów, których ta baza nie zna.",
		StorageOwnershipState.RestoredDatabase => "baza wygląda na przywróconą z kopii.",
		StorageOwnershipState.Unverified => "nie udało się sprawdzić, do kogo należy magazyn.",
		StorageOwnershipState.NotConfigured => "magazyn plików nie jest skonfigurowany.",
		_ => "brak przeszkód."
	};

	#endregion
}
