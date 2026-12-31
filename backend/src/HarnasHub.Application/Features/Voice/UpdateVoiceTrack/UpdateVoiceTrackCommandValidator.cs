using FluentValidation;
using HarnasHub.Application.Features.Voice.Shared;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceTrack;

/// <summary>Validation rules for <see cref="UpdateVoiceTrackCommand"/>.</summary>
public class UpdateVoiceTrackCommandValidator : AbstractValidator<UpdateVoiceTrackCommand>
{
	#region Constructors

	public UpdateVoiceTrackCommandValidator() => this.AddAssignmentRules(x => x.UserId, x => x.Alias);

	#endregion
}
