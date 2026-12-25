#region Usings

using System.Globalization;

#endregion

namespace HarnasHub.Api.Common;

/// <summary>Tells the client the hard maximum of a list, so a response of that size can be shown as possibly cut off.</summary>
public static class ListLimitExtensions
{
	#region Public Fields

	/// <summary>Response header carrying the list's maximum number of items.</summary>
	public const string HeaderName = "X-Result-Limit";

	#endregion

	#region Public Methods

	/// <summary>Adds <see cref="HeaderName"/> to the endpoint's responses.</summary>
	public static RouteHandlerBuilder WithListLimit(this RouteHandlerBuilder builder, int max) =>
		builder.AddEndpointFilter(async (context, next) =>
		{
			context.HttpContext.Response.Headers[HeaderName] = max.ToString(CultureInfo.InvariantCulture);
			return await next(context);
		});

	#endregion
}
