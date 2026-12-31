using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Options;
using HarnasHub.Infrastructure.Voice;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace HarnasHub.Tests.Infrastructure.Voice;

public class VoiceRecordingServiceTests
{
	#region Private Fields

	private const string Token = "not-a-real-token";

	#endregion

	#region Public Methods

	[Theory]
	[InlineData("", "1", true, "VoiceRecording__BotToken")]
	[InlineData(Token, "", true, "DiscordOAuth__RequiredGuildId")]
	[InlineData(Token, "moj-serwer", true, "DiscordOAuth__RequiredGuildId")]
	[InlineData(Token, "1", false, "S3__")]
	public async Task Without_full_configuration_it_is_off_and_says_why(string token, string guildId, bool hasStorage, string missing)
	{
		using var service = Create(token, guildId, hasStorage);

		await service.StartAsync(CancellationToken.None);
		await service.ExecuteTask!;

		var status = service.Status;
		Assert.Equal((false, false), (status.IsConfigured, status.IsConnected));
		Assert.Contains(missing, status.Problem);
		Assert.DoesNotContain(Token, status.Problem);
		var started = await ((IVoiceRecorder)service).StartAsync("10", Guid.NewGuid(), CancellationToken.None);
		Assert.Equal(status.Problem, started.FirstError.Description);
		Assert.True((await ((IVoiceRecorder)service).StopAsync(CancellationToken.None)).IsError);
	}

	#endregion

	#region Private Methods

	private static VoiceRecordingService Create(string token, string guildId, bool hasStorage) => new(
		Options.Create(new VoiceRecordingSettings { BotToken = token }),
		Options.Create(new DiscordOAuthSettings { RequiredGuildId = guildId }),
		new ConfigurationBuilder().Build(),
		new TestFileStorage(hasStorage),
		new TestStorageOwnership(),
		new TestRealtimeNotifier(),
		new ServiceCollection().BuildServiceProvider().GetRequiredService<IServiceScopeFactory>(),
		new ManualTime(),
		NullLogger<VoiceRecordingService>.Instance);

	#endregion
}
