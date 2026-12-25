namespace HarnasHub.Application.Features.OpponentReport.Ai;

/// <summary>Everything that leaves the server about one opponent: team numbers only — no nicks, SteamIDs, team name, dates,
/// notes or file names.</summary>
public record AiOpponentInput(IReadOnlyList<AiOpponentMetric> Metrics);

/// <summary>One team number; <paramref name="Id"/> (e.g. <c>Mirage:T:Target:A</c>) is what a point cites.</summary>
public record AiOpponentMetric(string Id, int Count, int Sample, string Confidence);

/// <summary>A point as the model returned it, before its evidence is checked.</summary>
public record AiOpponentPointDraft(string Text, IReadOnlyList<string> Metrics);
