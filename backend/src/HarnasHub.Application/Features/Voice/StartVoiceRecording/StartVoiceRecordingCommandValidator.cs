using FluentValidation;

namespace HarnasHub.Application.Features.Voice.StartVoiceRecording;

/// <summary>Validation rules for <see cref="StartVoiceRecordingCommand"/>.</summary>
public class StartVoiceRecordingCommandValidator : AbstractValidator<StartVoiceRecordingCommand>
{
	#region Constructors

	public StartVoiceRecordingCommandValidator()
	{
		RuleFor(x => x.ChannelId).NotEmpty().MaximumLength(32).WithMessage("Wybierz kanał.");
	}

	#endregion
}
