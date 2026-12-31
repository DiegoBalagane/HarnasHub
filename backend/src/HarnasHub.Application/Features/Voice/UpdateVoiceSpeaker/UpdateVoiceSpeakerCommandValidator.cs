using FluentValidation;
using HarnasHub.Application.Features.Voice.Shared;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceSpeaker;

/// <summary>Validation rules for <see cref="UpdateVoiceSpeakerCommand"/>.</summary>
public class UpdateVoiceSpeakerCommandValidator : AbstractValidator<UpdateVoiceSpeakerCommand>
{
	#region Constructors

	public UpdateVoiceSpeakerCommandValidator() => this.AddAssignmentRules(x => x.UserId, x => x.Alias);

	#endregion
}
