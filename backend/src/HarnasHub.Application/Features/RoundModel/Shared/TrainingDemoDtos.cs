#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Application.Features.RoundModel.Shared;

/// <summary>One uploaded pro demo as the admin panel lists it.</summary>
public record TrainingDemoDto(
	Guid Id,
	MapName? MapName,
	string? RawMapName,
	int RoundsCount,
	DateTime PlayedAtUtc,
	string Source,
	DateTime CreatedAtUtc,
	bool HasBenchmarks,
	string? FileName)
{
	/// <summary>Maps the row.</summary>
	public static TrainingDemoDto From(TrainingDemo demo) =>
		new(demo.Id, demo.MapName, demo.RawMapName, demo.RoundsCount, demo.PlayedAtUtc, demo.Source, demo.CreatedAtUtc, demo.PlayerMetricsJson != null, demo.FileName);
}

/// <summary>How an analysis ended: <paramref name="Demo"/> is the new row, or null when <paramref name="DuplicateReason"/>
/// says why nothing was added. <paramref name="Warning"/> flags something to check in a demo that was added.</summary>
public record TrainingDemoAnalysisDto(TrainingDemoDto? Demo, string? DuplicateReason, string? Warning = null);

/// <summary>Uploaded demos on one map.</summary>
public record MapDemoCountDto(MapName Map, int Demos);
