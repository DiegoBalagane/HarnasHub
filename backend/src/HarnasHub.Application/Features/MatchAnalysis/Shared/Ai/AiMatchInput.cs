namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>Everything that leaves the server for one match: no nicks, SteamIDs, opponent name, date or match ID.</summary>
public record AiMatchInput(string? Map, IReadOnlyList<AiPlayerInput> Players);

/// <summary>One of our players under a random pseudonym that is different in every request.</summary>
public record AiPlayerInput(string Player, IReadOnlyList<AiMetricInput> Metrics, IReadOnlyList<AiRoundFact> Rounds);

/// <summary>One computed metric; <paramref name="Id"/> is what a finding cites (<c>Name:Side</c> or <c>Name:Side:Variant</c>).</summary>
public record AiMetricInput(string Id, int Numerator, int Sample, int MinimumSample);

/// <summary>What one player did in one round.</summary>
public record AiRoundFact(
	int Round,
	string Side,
	bool? Won,
	string? TeamBuy,
	int Kills,
	int Assists,
	bool OpeningKill,
	bool OpeningDeath,
	bool Died,
	int? DeathSecond,
	string? DeathZone,
	bool DeathTraded,
	bool BombPlanted);

/// <summary>A finding as the model returned it, before its evidence is checked.</summary>
public record AiFindingDraft(
	string Player,
	string Type,
	string Text,
	IReadOnlyList<string> Metrics,
	IReadOnlyList<int> Rounds,
	string Confidence);
