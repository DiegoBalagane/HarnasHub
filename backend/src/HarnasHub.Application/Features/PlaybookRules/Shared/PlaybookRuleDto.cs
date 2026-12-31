namespace HarnasHub.Application.Features.PlaybookRules.Shared;

/// <summary>One team rule; <paramref name="MapName"/> is null for a rule of every map.</summary>
public record PlaybookRuleDto(string Topic, string? MapName, string Text, DateTime UpdatedAtUtc);
