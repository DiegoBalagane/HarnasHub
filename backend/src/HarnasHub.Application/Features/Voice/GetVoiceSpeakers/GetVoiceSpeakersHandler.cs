using ErrorOr;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Voice.Shared;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.GetVoiceSpeakers;

/// <summary>Handles <see cref="GetVoiceSpeakersQuery"/>.</summary>
public class GetVoiceSpeakersHandler(IApplicationDbContext dbContext)
	: IRequestHandler<GetVoiceSpeakersQuery, ErrorOr<IReadOnlyList<VoiceSpeakerDto>>>
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<ErrorOr<IReadOnlyList<VoiceSpeakerDto>>> Handle(
		GetVoiceSpeakersQuery request, CancellationToken cancellationToken)
	{
		var naming = await VoiceNaming.LoadAsync(dbContext, cancellationToken);
		var speakers = await dbContext.VoiceSpeakers.AsNoTracking().ToListAsync(cancellationToken);

		IReadOnlyList<VoiceSpeakerDto> result =
		[
			.. speakers
				.Select(speaker =>
				{
					var identity = naming.Resolve(speaker);
					return new VoiceSpeakerDto(
						speaker.Id, identity.Name, speaker.DiscordName, speaker.UserId, speaker.Alias, identity.IsUnknown);
				})
				.OrderBy(speaker => speaker.Name, StringComparer.CurrentCultureIgnoreCase)
		];

		return ErrorOrFactory.From(result);
	}

	#endregion
}
