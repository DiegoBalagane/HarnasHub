#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Nades.Shared;
using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;
using Microsoft.EntityFrameworkCore;

#endregion

namespace HarnasHub.Application.Features.Tactics.Shared;

/// <summary>Links grenades of a tactic to the nade library: an existing entry with a landing within
/// <see cref="DemoNadeFormatter.DuplicateLandingDistance"/>, or a newly created one.</summary>
public class NadeLibraryLinker
{
	#region Private Fields

	private readonly IApplicationDbContext _dbContext;
	private readonly List<NadeEntry> _candidates;
	private readonly MapName _mapName;
	private readonly MapSide _side;
	private readonly Guid _userId;

	#endregion

	#region Constructors

	private NadeLibraryLinker(
		IApplicationDbContext dbContext, List<NadeEntry> candidates, MapName mapName, MapSide side, Guid userId)
	{
		_dbContext = dbContext;
		_candidates = candidates;
		_mapName = mapName;
		_side = side;
		_userId = userId;
	}

	#endregion

	#region Public Methods

	public static async Task<NadeLibraryLinker> LoadAsync(
		IApplicationDbContext dbContext, MapName mapName, MapSide side, Guid userId, CancellationToken cancellationToken)
	{
		var candidates = await dbContext.NadeEntries
			.Where(n => n.MapName == mapName && n.LandingX != null && n.LandingY != null)
			.ToListAsync(cancellationToken);

		return new NadeLibraryLinker(dbContext, candidates, mapName, side, userId);
	}

	/// <summary>The id of the entry for this throw; a new entry is staged, the caller saves. An empty title is generated
	/// from the type and the map zones.</summary>
	public Guid LinkOrCreate(
		GrenadeType type, float? throwX, float? throwY, float landX, float landY, string? title, string? description)
	{
		var existing = DemoNadeFormatter.FindDuplicate(_candidates, _mapName, type, _side, landX, landY);
		if (existing is not null)
		{
			return existing.Id;
		}

		var entry = new NadeEntry
		{
			Id = Guid.NewGuid(),
			MapName = _mapName,
			Type = type,
			Side = _side,
			Title = NadeNaming.Resolve(title, _mapName, type, throwX, throwY, landX, landY),
			Description = string.IsNullOrWhiteSpace(description) ? null : description,
			LandingX = landX,
			LandingY = landY,
			ThrowX = throwX,
			ThrowY = throwY,
			CreatedByUserId = _userId,
			CreatedAtUtc = DateTime.UtcNow
		};

		_dbContext.NadeEntries.Add(entry);

		// Added to the candidates too, so the same lineup thrown twice becomes one library entry.
		_candidates.Add(entry);
		return entry.Id;
	}

	#endregion
}
