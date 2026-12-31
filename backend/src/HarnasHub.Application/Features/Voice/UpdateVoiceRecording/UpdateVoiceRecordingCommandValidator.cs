using FluentValidation;

namespace HarnasHub.Application.Features.Voice.UpdateVoiceRecording;

/// <summary>Validation rules for <see cref="UpdateVoiceRecordingCommand"/>.</summary>
public class UpdateVoiceRecordingCommandValidator : AbstractValidator<UpdateVoiceRecordingCommand>
{
	#region Public Fields

	/// <summary>A best of five and some spare.</summary>
	public const int MaxLinkedMatches = 20;

	#endregion

	#region Constructors

	public UpdateVoiceRecordingCommandValidator()
	{
		RuleFor(x => x.LinkedMatchIds)
			.Must(ids => ids is null || ids.Count <= MaxLinkedMatches)
			.WithMessage("Nagranie można przypiąć najwyżej do 20 meczów.");
	}

	#endregion
}
