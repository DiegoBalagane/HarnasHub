using HarnasHub.Core.Options;

namespace HarnasHub.Api.Common;

/// <summary>Configuration that lets the app start but is probably a mistake, said once in the deploy log.</summary>
public static class StartupWarnings
{
	#region Public Methods

	/// <summary>Warns outside Development when no Discord server is required, so any Discord account can sign in.</summary>
	public static void CheckRequiredGuild(ILogger logger, IConfiguration configuration, IHostEnvironment environment)
	{
		if (!environment.IsDevelopment()
			&& string.IsNullOrWhiteSpace(configuration[$"{DiscordOAuthSettings.SectionName}:{nameof(DiscordOAuthSettings.RequiredGuildId)}"]))
		{
			logger.LogWarning(
				"DiscordOAuth:RequiredGuildId jest puste: każde konto Discord może się zalogować (jako Gość). Ustaw ID serwera drużyny.");
		}
	}

	#endregion
}
