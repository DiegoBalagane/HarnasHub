#region Usings

using System.Net.Http.Json;
using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Common.Notifications;
using HarnasHub.Core.Enums;
using HarnasHub.Core.Options;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

#endregion

namespace HarnasHub.Infrastructure.Notifications;

/// <summary>Posts to a channel's Discord incoming webhook (falling back to <c>Discord:WebhookUrl</c>); silently does nothing when neither is configured.</summary>
public class DiscordWebhookNotifier(HttpClient httpClient, IOptions<DiscordSettings> settings, ILogger<DiscordWebhookNotifier> logger)
	: IDiscordNotifier
{
	#region Public Methods

	/// <inheritdoc />
	public async Task<bool> SendAsync(DiscordChannel channel, string message, CancellationToken cancellationToken = default)
	{
		var webhookUrl = settings.Value.GetWebhookUrl(channel);

		if (webhookUrl.Length == 0)
		{
			logger.LogInformation("Discord webhook kanału {Channel} nie jest skonfigurowany — pomijam wiadomość: {Message}", channel, message);
			return false;
		}

		try
		{
			// No mention in a message ever pings anyone: names and titles come from users and third parties.
			var payload = new { content = DiscordMessage.Truncate(message), allowed_mentions = new { parse = Array.Empty<string>() } };
			var response = await httpClient.PostAsJsonAsync(webhookUrl, payload, cancellationToken);

			if (!response.IsSuccessStatusCode)
			{
				logger.LogWarning("Discord webhook kanału {Channel} zwrócił {StatusCode}", channel, response.StatusCode);
			}

			return response.IsSuccessStatusCode;
		}
		// A client timeout also surfaces as OperationCanceledException and must not fail the request.
		catch (Exception ex) when (!cancellationToken.IsCancellationRequested)
		{
			// A failed Discord notification must never break the operation that triggered it.
			logger.LogError(ex, "Nie udało się wysłać wiadomości na Discorda (kanał {Channel})", channel);
			return false;
		}
	}

	#endregion
}
