#region Usings

using HarnasHub.Core.Entities;
using HarnasHub.Core.Enums;

#endregion

namespace HarnasHub.Infrastructure.Voice;

/// <summary>What to do when Discord closed the voice connection for good.</summary>
internal enum VoiceCloseDecision
{
	/// <summary>Too early to tell a kick from a moved voice server.</summary>
	Wait,

	/// <summary>Join the same channel again.</summary>
	Rejoin,

	/// <summary>Somebody removed the bot.</summary>
	Leave,

	/// <summary>Discord no longer accepts this version of the bot.</summary>
	Outdated
}

/// <summary>Decisions of the recording bot that need neither Discord nor the database.</summary>
internal static class RecordingRules
{
	#region Public Fields

	/// <summary>How long the bot stays on a channel without people.</summary>
	public static readonly TimeSpan EmptyChannelLimit = TimeSpan.FromMinutes(2);

	/// <summary>The longest recording.</summary>
	public static readonly TimeSpan MaxLength = TimeSpan.FromHours(5);

	/// <summary>How old the last stored sound may be for a recording to go on after a restart.</summary>
	public static readonly TimeSpan ResumeLimit = TimeSpan.FromMinutes(10);

	/// <summary>Pauses before each attempt to return to a channel the bot lost.</summary>
	public static readonly IReadOnlyList<TimeSpan> RejoinDelays =
		[TimeSpan.FromSeconds(2), TimeSpan.FromSeconds(4), TimeSpan.FromSeconds(8), TimeSpan.FromSeconds(16), TimeSpan.FromSeconds(30)];

	#endregion

	#region Private Fields

	private const int DisconnectedCode = 4014;
	private const int OutdatedCode = 4017;
	private const int CallTerminatedCode = 4022;
	private const double MaxLostShare = 0.05;
	private const double MaxUndecryptedShare = 0.10;

	// Fewer frames say nothing about the connection (one second of one voice).
	private const int MinFramesToJudge = 50;

	private static readonly TimeSpan EventWindowBefore = TimeSpan.FromHours(4);
	private static readonly TimeSpan EventWindowAfter = TimeSpan.FromHours(2);
	private static readonly TimeSpan CloseGrace = TimeSpan.FromSeconds(3);

	#endregion

	#region Public Methods

	/// <summary>Whether the person may use the commands: any member of the team except a guest.</summary>
	public static bool MayCommand(User? user) => user is not null && user.AccessLevel != AccessLevel.Guest;

	/// <summary>Why the recording should end by itself now, or null.</summary>
	public static VoiceRecordingEndReason? EndWithoutCommand(TimeSpan length, TimeSpan? emptyFor)
	{
		if (length >= MaxLength)
		{
			return VoiceRecordingEndReason.TimeLimit;
		}

		return emptyFor >= EmptyChannelLimit ? VoiceRecordingEndReason.ChannelEmpty : null;
	}

	/// <summary>The game nearest to the start of a recording, or null when none is close enough.</summary>
	public static Event? PickEvent(IEnumerable<Event> events, DateTime startedAtUtc) => events
		.Where(e => e.Type is EventType.Match or EventType.Scrim or EventType.Tournament)
		.Where(e => e.StartsAtUtc >= startedAtUtc - EventWindowBefore && e.StartsAtUtc <= startedAtUtc + EventWindowAfter)
		.MinBy(e => (e.StartsAtUtc - startedAtUtc).Duration());

	/// <summary>Start of the period <see cref="PickEvent"/> looks at.</summary>
	public static DateTime EventsFrom(DateTime startedAtUtc) => startedAtUtc - EventWindowBefore;

	/// <summary>End of the period <see cref="PickEvent"/> looks at.</summary>
	public static DateTime EventsTo(DateTime startedAtUtc) => startedAtUtc + EventWindowAfter;

	/// <summary>What to do <paramref name="closedFor"/> after Discord closed the voice connection with <paramref name="code"/>.</summary>
	public static VoiceCloseDecision AfterClose(int? code, bool serverChanged, TimeSpan closedFor) => code switch
	{
		OutdatedCode => VoiceCloseDecision.Outdated,
		DisconnectedCode or CallTerminatedCode when serverChanged => VoiceCloseDecision.Rejoin,
		DisconnectedCode or CallTerminatedCode when closedFor < CloseGrace => VoiceCloseDecision.Wait,
		DisconnectedCode or CallTerminatedCode => VoiceCloseDecision.Leave,
		_ => VoiceCloseDecision.Rejoin
	};

	/// <summary>Whether a recording interrupted by a restart goes on in the same tracks.</summary>
	public static bool CanResume(DateTime lastStoredUtc, DateTime nowUtc, int peopleOnChannel) =>
		nowUtc - lastStoredUtc < ResumeLimit && peopleOnChannel > 0;

	/// <summary>Whether so many packets went missing that the recording sounds bad.</summary>
	public static bool IsLossy(int packets, int lost) => packets > 0 && (double)lost / packets > MaxLostShare;

	/// <summary>Whether the bot fails to decrypt too much of what it hears.</summary>
	public static bool IsDeaf(int received, int undecrypted) =>
		received + undecrypted >= MinFramesToJudge && (double)undecrypted / (received + undecrypted) > MaxUndecryptedShare;

	#endregion
}
