namespace HarnasHub.Api.Common;

/// <summary>Keeps unknown API addresses away from the SPA fallback, which would answer them with index.html and 200 —
/// something an older client reads as a broken answer.</summary>
public static class UnknownApiFallback
{
	#region Public Fields

	/// <summary>Route of the SPA fallback: any path that is not a file and not under <c>/api</c>.</summary>
	public const string SpaPattern = "{*path:regex(^(?!api(/|$)).*$):nonfile}";

	#endregion

	#region Public Methods

	/// <summary>Answers an <c>/api</c> request no route matched with a 404 problem. Other methods than GET and HEAD are
	/// refused by routing with 405 first, for known and unknown addresses alike.</summary>
	public static void UseUnknownApiNotFound(this IApplicationBuilder app) =>
		app.Use(async (context, next) =>
		{
			if (context.GetEndpoint() is null && context.Request.Path.StartsWithSegments("/api"))
			{
				await TypedResults.Problem(title: "Nie znaleziono zasobu.", statusCode: StatusCodes.Status404NotFound)
					.ExecuteAsync(context);
				return;
			}

			await next();
		});

	#endregion
}
