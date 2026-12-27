#region Usings

using ErrorOr;
using HarnasHub.Application.Features.RoundModel.Shared;
using HarnasHub.Core.Enums;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.ProBenchmarks.GetProDemos;

/// <summary>The uploaded pro demos and the uploads still waiting, running or not added. Manager only.</summary>
public record GetProDemosQuery : IRequest<ErrorOr<ProDemosDto>>;

/// <summary>Stored demos plus recent jobs.</summary>
public record ProDemosDto(bool StorageConfigured, IReadOnlyList<TrainingDemoDto> Demos, IReadOnlyList<ProDemoJobDto> Jobs);

/// <summary>An upload that is queued, running, failed, turned out to be a duplicate or was added with a warning.</summary>
public record ProDemoJobDto(
	Guid JobId,
	string? FileName,
	BackgroundJobStatus Status,
	int Progress,
	string? Stage,
	string? Error,
	string? DuplicateReason,
	DateTime CreatedAtUtc,
	string? Warning = null);
