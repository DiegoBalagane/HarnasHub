#region Usings

using ErrorOr;
using HarnasHub.Application.Features.RoundModel.Shared;
using MediatR;

#endregion

namespace HarnasHub.Application.Features.RoundModel.AnalyzeTrainingDemo;

/// <summary>Analyses one pro demo previously uploaded through the presigned demo upload. Manager only, enforced at the endpoint.</summary>
public record AnalyzeTrainingDemoCommand(string ObjectKey, DateTime PlayedAtUtc, string Source, string? FileName = null)
	: IRequest<ErrorOr<TrainingDemoAnalysisDto>>;
