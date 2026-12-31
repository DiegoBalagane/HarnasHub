using ErrorOr;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;

namespace HarnasHub.Application.Features.Voice.GetVoiceRecordings;

/// <summary>Recordings, newest first; with a match only those belonging to it.</summary>
public record GetVoiceRecordingsQuery(Guid? MatchResultId, int? Limit, int? Offset)
	: IRequest<ErrorOr<IReadOnlyList<VoiceRecordingDto>>>;
