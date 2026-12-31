using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Who a voice belongs to. The first set wins: the choice for the track, the "always" choice, the account with the
/// same Discord id, the name on Discord.</summary>
public sealed class VoiceNaming
{
	#region Private Fields

	private readonly Dictionary<Guid, Person> _byId;
	private readonly Dictionary<string, Person> _byDiscordId;

	#endregion

	#region Constructors

	private VoiceNaming(IReadOnlyList<Person> people)
	{
		_byId = people.ToDictionary(person => person.Id);
		_byDiscordId = people.Where(person => !string.IsNullOrEmpty(person.DiscordId))
			.GroupBy(person => person.DiscordId)
			.ToDictionary(group => group.Key, group => group.First());
	}

	#endregion

	#region Public Methods

	/// <summary>Reads the accounts once; the team is small.</summary>
	public static async Task<VoiceNaming> LoadAsync(IApplicationDbContext dbContext, CancellationToken cancellationToken) =>
		new(await dbContext.Users.AsNoTracking()
			.Select(u => new Person(u.Id, u.DiscordId, u.DisplayName, u.InGameNickname))
			.ToListAsync(cancellationToken));

	/// <summary>The name and account shown for <paramref name="track"/>, or for the speaker alone when it is null.</summary>
	public VoiceIdentity Resolve(VoiceSpeaker speaker, VoiceTrack? track = null)
	{
		if (Chosen(track?.UserId, track?.Alias) is { } own)
		{
			return own;
		}

		if (Chosen(speaker.UserId, speaker.Alias) is { } always)
		{
			return always;
		}

		return _byDiscordId.TryGetValue(speaker.DiscordId, out var account)
			? new VoiceIdentity(account.Name, account.Id, IsUnknown: false)
			: new VoiceIdentity(speaker.DiscordName, null, IsUnknown: true);
	}

	#endregion

	#region Private Methods

	/// <summary>A hand-made choice; an account that no longer exists counts as no choice.</summary>
	private VoiceIdentity? Chosen(Guid? userId, string? alias)
	{
		if (userId is { } id && _byId.TryGetValue(id, out var person))
		{
			return new VoiceIdentity(person.Name, id, IsUnknown: false);
		}

		return string.IsNullOrWhiteSpace(alias) ? null : new VoiceIdentity(alias, null, IsUnknown: false);
	}

	#endregion

	#region Private Types

	private sealed record Person(Guid Id, string DiscordId, string DisplayName, string? InGameNickname)
	{
		public string Name => string.IsNullOrWhiteSpace(InGameNickname) ? DisplayName : InGameNickname;
	}

	#endregion
}

/// <summary>A resolved name; <paramref name="IsUnknown"/> means nobody said who it is and there is no account.</summary>
public record VoiceIdentity(string Name, Guid? UserId, bool IsUnknown);
