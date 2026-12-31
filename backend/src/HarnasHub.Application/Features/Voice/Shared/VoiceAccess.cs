using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Enums;

namespace HarnasHub.Application.Features.Voice.Shared;

/// <summary>Who manages voice recordings.</summary>
public static class VoiceAccess
{
	#region Public Methods

	/// <summary>True for a Coach or a Manager.</summary>
	public static bool IsVoiceStaff(this ICurrentUserService user) => user.IsCoach || user.Role == nameof(AccessLevel.Manager);

	#endregion
}
