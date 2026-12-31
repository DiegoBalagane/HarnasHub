using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.GetVoiceStatus;

/// <summary>Handles <see cref="GetVoiceStatusQuery"/>.</summary>
public class GetVoiceStatusHandler(IApplicationDbContext dbContext, IVoiceRecorder recorder, ICurrentUserService currentUser)
	: IRequestHandler<GetVoiceStatusQuery, ErrorOr<VoiceStatusDto>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<VoiceStatusDto>> Handle(GetVoiceStatusQuery request, CancellationToken cancellationToken)
	{
		var status = recorder.Status;
		var live = status.RecordingId is { } id
			? await dbContext.VoiceRecordings.AsNoTracking()
				.Where(r => r.Id == id)
				.Select(r => new LiveVoiceRecordingDto(r.Id, r.ChannelName, r.StartedAtUtc))
				.FirstOrDefaultAsync(cancellationToken)
			: null;

		return new VoiceStatusDto(
			status.IsConfigured,
			status.IsConnected,
			currentUser.IsVoiceStaff() ? status.Problem : null,
			live,
			status.Channels,
			await dbContext.VoiceRecordings.AnyAsync(cancellationToken));
	}

	#endregion
}
