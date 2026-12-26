#region Usings

using System.Linq.Expressions;
using HarnasHub.Core.Entities;

#endregion

namespace HarnasHub.Application.Features.Nades.Shared;

/// <summary>Maps <see cref="NadeEntry"/> to <see cref="NadeEntryDto"/>, both in queries and in memory.</summary>
public static class NadeMapping
{
	#region Public Properties

	/// <summary>Projection usable inside an EF query.</summary>
	public static Expression<Func<NadeEntry, NadeEntryDto>> Projection { get; } = n => new NadeEntryDto(
		n.Id, n.MapName, n.Type.ToString(), n.Title, n.Description, n.YoutubeUrl,
		n.LandingX, n.LandingY, n.CreatedByUserId, n.ThrowX, n.ThrowY, n.Side, n.VideoId, n.VideoDurationMs);

	#endregion

	#region Public Methods

	/// <summary>DTO of an already loaded entry.</summary>
	public static NadeEntryDto ToDto(this NadeEntry entry) => Compiled.Value(entry);

	#endregion

	#region Private Fields

	private static readonly Lazy<Func<NadeEntry, NadeEntryDto>> Compiled = new(() => Projection.Compile());

	#endregion
}
