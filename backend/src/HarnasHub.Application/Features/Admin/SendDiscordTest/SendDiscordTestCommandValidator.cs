using FluentValidation;

namespace HarnasHub.Application.Features.Admin.SendDiscordTest;

/// <summary>Validation rules for <see cref="SendDiscordTestCommand"/>.</summary>
public class SendDiscordTestCommandValidator : AbstractValidator<SendDiscordTestCommand>
{
	#region Constructors

	public SendDiscordTestCommandValidator()
	{
		RuleFor(x => x.Channel).IsInEnum().WithMessage("Nieznany kanał Discorda.");
	}

	#endregion
}
