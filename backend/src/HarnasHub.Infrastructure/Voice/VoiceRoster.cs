#region Usings

using System.Collections.Concurrent;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>Who sits on which voice channel of the team's server, as Discord last said.</summary>
internal sealed class VoiceRoster
{
	#region Private Fields

	private readonly ConcurrentDictionary<string, string> _channels = new();
	private readonly ConcurrentDictionary<string, Person> _people = new();

	#endregion

	#region Public Methods

	/// <summary>Forgets who sits where, before a full list arrives.</summary>
	public void Clear() => _channels.Clear();

	/// <summary>Remembers what somebody is called and whether it is a bot.</summary>
	public void Meet(string discordId, string name, bool isBot) => _people[discordId] = new Person(name, isBot);

	/// <summary>Moves a person to a channel; null means they left.</summary>
	public void Move(string discordId, string? channelId)
	{
		if (channelId is null)
		{
			_channels.TryRemove(discordId, out _);
		}
		else
		{
			_channels[discordId] = channelId;
		}
	}

	/// <summary>The channel the person is on, or null.</summary>
	public string? ChannelOf(string discordId) => _channels.GetValueOrDefault(discordId);

	/// <summary>People on the channel, bots not counted.</summary>
	public int CountPeople(string channelId) => _channels.Count(entry => entry.Value == channelId && !IsBot(entry.Key));

	/// <summary>Whether this is a known bot.</summary>
	public bool IsBot(string discordId) => _people.TryGetValue(discordId, out var person) && person.IsBot;

	/// <summary>Name on Discord, or null when Discord has not told it.</summary>
	public string? NameOf(string discordId) => _people.GetValueOrDefault(discordId)?.Name;

	#endregion

	#region Private Types

	private sealed record Person(string Name, bool IsBot);

	#endregion
}
