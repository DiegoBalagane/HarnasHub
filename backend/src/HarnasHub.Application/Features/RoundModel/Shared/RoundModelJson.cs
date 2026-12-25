#region Usings

using System.Text.Json;
using System.Text.Json.Serialization;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>JSON settings for everything the round model stores.</summary>
public static class RoundModelJson
{
	#region Public Properties

	/// <summary>Web defaults with enums written by name, so reordering an enum cannot change a stored result.</summary>
	public static JsonSerializerOptions Options { get; } = new(JsonSerializerDefaults.Web)
	{
		Converters = { new JsonStringEnumConverter() }
	};

	#endregion
}
