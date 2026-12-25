namespace HarnasHub.Core.Enums;

/// <summary>Where a player sits in the roster: the starting five or the bench. No slot, and the legacy <c>StandIn</c> value, count as bench.</summary>
public enum RosterSlot
{
	Main = 0,
	Bench = 1,
	StandIn = 2
}
