namespace HarnasHub.Application.Common.Querying;

/// <summary>Applies the optional paging of a list endpoint while always enforcing that list's hard maximum.</summary>
public static class Paging
{
	#region Public Methods

	/// <summary>Skips <paramref name="offset"/> rows and takes at most <paramref name="limit"/> of them, never more than <paramref name="max"/>.</summary>
	public static IQueryable<T> Page<T>(this IQueryable<T> query, int? limit, int? offset, int max) =>
		query.Skip(Math.Max(0, offset ?? 0)).Take(Math.Clamp(limit ?? max, 1, max));

	#endregion
}
