using ErrorOr;
using HarnasHub.Application.Abstractions;
using MediatR;

namespace HarnasHub.Application.Features.Admin.SendDiscordTest;

/// <summary>Handles <see cref="SendDiscordTestCommand"/>, reporting whether Discord accepted the message.</summary>
public class SendDiscordTestHandler(IDiscordNotifier notifier, IIntegrationSettings integrationSettings)
	: IRequestHandler<SendDiscordTestCommand, ErrorOr<Success>>
{
	#region Public Fields

	/// <summary>The text posted to the channel.</summary>
	public const string TestMessage = "HarnasHub: wiadomość testowa. Ten kanał działa.";

	#endregion

	#region Public Methods

	public async Task<ErrorOr<Success>> Handle(SendDiscordTestCommand request, CancellationToken cancellationToken)
	{
		if (!integrationSettings.IsDiscordChannelConfigured(request.Channel))
		{
			return Error.Validation("Admin.DiscordNotConfigured", "Ten kanał Discorda nie ma skonfigurowanego webhooka.");
		}

		return await notifier.SendAsync(request.Channel, TestMessage, cancellationToken)
			? Result.Success
			: Error.Failure("Admin.DiscordFailed", "Discord nie przyjął wiadomości. Sprawdź adres webhooka.");
	}

	#endregion
}
