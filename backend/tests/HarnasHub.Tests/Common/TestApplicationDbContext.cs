using HarnasHub.Application.Abstractions;
using HarnasHub.Core.Entities;
using HarnasHub.Infrastructure.Database.Configurations;
using Microsoft.EntityFrameworkCore;

namespace HarnasHub.Tests.Common;

/// <summary>In-memory <see cref="IApplicationDbContext"/> used to exercise handlers without a real database.</summary>
public class TestApplicationDbContext(DbContextOptions<TestApplicationDbContext> options)
	: DbContext(options), IApplicationDbContext
{
	#region Private Fields

	private readonly DbContextOptions<TestApplicationDbContext> _options = options;

	#endregion

	#region Public Properties

	public DbSet<User> Users => Set<User>();
	public DbSet<Event> Events => Set<Event>();
	public DbSet<Core.Entities.Availability> Availabilities => Set<Core.Entities.Availability>();
	public DbSet<TaskItem> Tasks => Set<TaskItem>();
	public DbSet<MatchResult> MatchResults => Set<MatchResult>();
	public DbSet<MatchDemoAnalysis> MatchDemoAnalyses => Set<MatchDemoAnalysis>();
	public DbSet<NadeEntry> NadeEntries => Set<NadeEntry>();
	public DbSet<TrainingMaterial> TrainingMaterials => Set<TrainingMaterial>();
	public DbSet<PlayerMatchStat> PlayerMatchStats => Set<PlayerMatchStat>();
	public DbSet<PlayerMatchMetric> PlayerMatchMetrics => Set<PlayerMatchMetric>();
	public DbSet<MatchInsightRating> MatchInsightRatings => Set<MatchInsightRating>();
	public DbSet<OpponentNote> OpponentNotes => Set<OpponentNote>();
	public DbSet<PlayerAvailabilityDay> PlayerAvailabilityDays => Set<PlayerAvailabilityDay>();
	public DbSet<Vacation> Vacations => Set<Vacation>();
	public DbSet<MapPositionAssignment> MapPositionAssignments => Set<MapPositionAssignment>();
	public DbSet<MapTextAnnotation> MapTextAnnotations => Set<MapTextAnnotation>();
	public DbSet<UserSecondaryTeamRole> UserSecondaryTeamRoles => Set<UserSecondaryTeamRole>();
	public DbSet<Tactic> Tactics => Set<Tactic>();
	public DbSet<TacticPoint> TacticPoints => Set<TacticPoint>();
	public DbSet<TacticPlayer> TacticPlayers => Set<TacticPlayer>();
	public DbSet<TacticStep> TacticSteps => Set<TacticStep>();
	public DbSet<TacticStepPosition> TacticStepPositions => Set<TacticStepPosition>();
	public DbSet<TacticThrow> TacticThrows => Set<TacticThrow>();
	public DbSet<Tournament> Tournaments => Set<Tournament>();
	public DbSet<League> Leagues => Set<League>();
	public DbSet<AnalysisBoard> AnalysisBoards => Set<AnalysisBoard>();
	public DbSet<AttendanceIncident> AttendanceIncidents => Set<AttendanceIncident>();
	public DbSet<MapPoolEntry> MapPoolEntries => Set<MapPoolEntry>();
	public DbSet<EventVetoStep> EventVetoSteps => Set<EventVetoStep>();
	public DbSet<EventGamePlan> EventGamePlans => Set<EventGamePlan>();
	public DbSet<EventGamePlanItem> EventGamePlanItems => Set<EventGamePlanItem>();
	public DbSet<TrainingAgendaItem> TrainingAgendaItems => Set<TrainingAgendaItem>();
	public DbSet<NadeSkill> NadeSkills => Set<NadeSkill>();
	public DbSet<PlayerGoal> PlayerGoals => Set<PlayerGoal>();
	public DbSet<ReadReceipt> ReadReceipts => Set<ReadReceipt>();
	public DbSet<RoundComment> RoundComments => Set<RoundComment>();
	public DbSet<OpponentFaceitLink> OpponentFaceitLinks => Set<OpponentFaceitLink>();
	public DbSet<FaceitPlayer> FaceitPlayers => Set<FaceitPlayer>();
	public DbSet<FaceitMatch> FaceitMatches => Set<FaceitMatch>();
	public DbSet<FaceitMatchPlayerStat> FaceitMatchPlayerStats => Set<FaceitMatchPlayerStat>();
	public DbSet<OpponentReportSnapshot> OpponentReportSnapshots => Set<OpponentReportSnapshot>();
	public DbSet<OpponentDemoAnalysis> OpponentDemoAnalyses => Set<OpponentDemoAnalysis>();
	public DbSet<BackgroundJob> BackgroundJobs => Set<BackgroundJob>();
	public DbSet<HiddenOpponent> HiddenOpponents => Set<HiddenOpponent>();
	public DbSet<TeamInfoEntry> TeamInfoEntries => Set<TeamInfoEntry>();
	public DbSet<SteamLinkAttempt> SteamLinkAttempts => Set<SteamLinkAttempt>();
	public DbSet<TrainingDemo> TrainingDemos => Set<TrainingDemo>();
	public DbSet<RoundModelVersion> RoundModelVersions => Set<RoundModelVersion>();
	public DbSet<ProBenchmark> ProBenchmarks => Set<ProBenchmark>();
	public DbSet<PlaybookRule> PlaybookRules => Set<PlaybookRule>();
	public DbSet<ProTeamBenchmark> ProTeamBenchmarks => Set<ProTeamBenchmark>();
	public DbSet<VoiceSpeaker> VoiceSpeakers => Set<VoiceSpeaker>();
	public DbSet<VoiceRecording> VoiceRecordings => Set<VoiceRecording>();
	public DbSet<VoiceTrack> VoiceTracks => Set<VoiceTrack>();

	#endregion

	#region Public Methods

	/// <summary>Another context over the same database, as a concurrent request would have.</summary>
	public TestApplicationDbContext CreateSibling() => new(_options);

	/// <summary>Creates a context backed by a fresh, isolated in-memory database.</summary>
	public static TestApplicationDbContext Create()
	{
		var options = new DbContextOptionsBuilder<TestApplicationDbContext>()
			.UseInMemoryDatabase($"HarnasHubTests-{Guid.NewGuid()}")
			.Options;

		return new TestApplicationDbContext(options);
	}

	#endregion

	#region Protected Methods

	/// <summary>The tactic tables have composite and custom foreign keys that conventions cannot work out.</summary>
	protected override void OnModelCreating(ModelBuilder modelBuilder)
	{
		modelBuilder.ApplyConfiguration(new TacticConfiguration());
		modelBuilder.ApplyConfiguration(new TacticPlayerConfiguration());
		modelBuilder.ApplyConfiguration(new TacticStepConfiguration());
		modelBuilder.ApplyConfiguration(new TacticStepPositionConfiguration());
		modelBuilder.ApplyConfiguration(new TacticThrowConfiguration());
	}

	#endregion
}
