using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Application.Abstractions;

/// <summary>Persistence contract the Application layer depends on, implemented by Infrastructure.</summary>
public interface IApplicationDbContext
{
	DbSet<User> Users { get; }
	DbSet<Event> Events { get; }
	DbSet<Availability> Availabilities { get; }
	DbSet<TaskItem> Tasks { get; }
	DbSet<MatchResult> MatchResults { get; }
	DbSet<MatchDemoAnalysis> MatchDemoAnalyses { get; }
	DbSet<NadeEntry> NadeEntries { get; }
	DbSet<TrainingMaterial> TrainingMaterials { get; }
	DbSet<PlayerMatchStat> PlayerMatchStats { get; }
	DbSet<PlayerMatchMetric> PlayerMatchMetrics { get; }
	DbSet<MatchInsightRating> MatchInsightRatings { get; }
	DbSet<OpponentNote> OpponentNotes { get; }
	DbSet<PlayerAvailabilityDay> PlayerAvailabilityDays { get; }
	DbSet<Vacation> Vacations { get; }
	DbSet<MapPositionAssignment> MapPositionAssignments { get; }
	DbSet<MapTextAnnotation> MapTextAnnotations { get; }
	DbSet<UserSecondaryTeamRole> UserSecondaryTeamRoles { get; }
	DbSet<Tactic> Tactics { get; }
	DbSet<TacticPoint> TacticPoints { get; }
	DbSet<TacticPlayer> TacticPlayers { get; }
	DbSet<TacticStep> TacticSteps { get; }
	DbSet<TacticStepPosition> TacticStepPositions { get; }
	DbSet<TacticThrow> TacticThrows { get; }
	DbSet<Tournament> Tournaments { get; }
	DbSet<League> Leagues { get; }
	DbSet<AnalysisBoard> AnalysisBoards { get; }
	DbSet<AttendanceIncident> AttendanceIncidents { get; }
	DbSet<MapPoolEntry> MapPoolEntries { get; }
	DbSet<EventVetoStep> EventVetoSteps { get; }
	DbSet<EventGamePlan> EventGamePlans { get; }
	DbSet<EventGamePlanItem> EventGamePlanItems { get; }
	DbSet<TrainingAgendaItem> TrainingAgendaItems { get; }
	DbSet<NadeSkill> NadeSkills { get; }
	DbSet<PlayerGoal> PlayerGoals { get; }
	DbSet<ReadReceipt> ReadReceipts { get; }
	DbSet<RoundComment> RoundComments { get; }
	DbSet<OpponentFaceitLink> OpponentFaceitLinks { get; }
	DbSet<FaceitPlayer> FaceitPlayers { get; }
	DbSet<FaceitMatch> FaceitMatches { get; }
	DbSet<FaceitMatchPlayerStat> FaceitMatchPlayerStats { get; }
	DbSet<OpponentReportSnapshot> OpponentReportSnapshots { get; }
	DbSet<OpponentDemoAnalysis> OpponentDemoAnalyses { get; }
	DbSet<BackgroundJob> BackgroundJobs { get; }
	DbSet<HiddenOpponent> HiddenOpponents { get; }
	DbSet<TeamInfoEntry> TeamInfoEntries { get; }
	DbSet<SteamLinkAttempt> SteamLinkAttempts { get; }
	DbSet<TrainingDemo> TrainingDemos { get; }
	DbSet<RoundModelVersion> RoundModelVersions { get; }
	DbSet<ProBenchmark> ProBenchmarks { get; }
	DbSet<PlaybookRule> PlaybookRules { get; }
	DbSet<ProTeamBenchmark> ProTeamBenchmarks { get; }
	DbSet<VoiceSpeaker> VoiceSpeakers { get; }
	DbSet<VoiceRecording> VoiceRecordings { get; }
	DbSet<VoiceTrack> VoiceTracks { get; }

	Task<int> SaveChangesAsync(CancellationToken cancellationToken);
}
