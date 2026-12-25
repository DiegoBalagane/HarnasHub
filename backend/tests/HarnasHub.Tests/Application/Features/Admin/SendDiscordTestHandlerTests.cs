using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.Admin.SendDiscordTest;
using HarnasHub.Core.Enums;
using HarnasHub.Tests.Common;

namespace HarnasHub.Tests.Application.Features.Admin;

public class SendDiscordTestHandlerTests
{
	[Theory]
	[InlineData(true, true, false, 1)]
	[InlineData(true, false, true, 1)]
	[InlineData(false, true, true, 0)]
	public async Task Handle_ReportsDelivery(bool configured, bool delivers, bool isError, int sent)
	{
		var notifier = new TestDiscordNotifier { Delivers = delivers };

		var result = await new SendDiscordTestHandler(notifier, new OneChannelSettings(configured))
			.Handle(new SendDiscordTestCommand(DiscordChannel.DemoReview), CancellationToken.None);

		Assert.Equal(isError, result.IsError);
		Assert.Equal(sent, notifier.Sent.Count);
	}

	/// <summary>Settings in which only the demo review channel may be configured.</summary>
	private sealed class OneChannelSettings(bool configured) : IIntegrationSettings
	{
		public bool IsDiscordWebhookConfigured => configured;

		public bool IsFrontendBaseUrlConfigured => false;

		public bool IsSteamOpenIdConfigured => false;

		public bool IsDiscordChannelConfigured(DiscordChannel channel) => configured && channel == DiscordChannel.DemoReview;
	}
}
