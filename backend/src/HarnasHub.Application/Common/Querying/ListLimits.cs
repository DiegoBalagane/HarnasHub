namespace HarnasHub.Application.Common.Querying;

/// <summary>Hard maximums of the list endpoints; a caller may ask for less, never for more.</summary>
public static class ListLimits
{
	#region Public Fields

	public const int Results = 1000;
	public const int Events = 500;
	public const int Incidents = 1000;
	public const int AnalysisBoards = 200;
	public const int Nades = 1000;
	public const int Tactics = 500;
	public const int Materials = 500;
	public const int Tasks = 500;
	public const int StatsHistory = 500;
	public const int Vacations = 500;
	public const int Leagues = 500;
	public const int Tournaments = 500;
	public const int OpponentDemos = 100;
	public const int OpponentNotes = 500;
	public const int VoiceRecordings = 100;

	#endregion
}
