#region Usings

using HarnasHub.Application.Abstractions;
using HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

#endregion

namespace HarnasHub.Tests.Common;

/// <summary>Fake <see cref="IInsightGenerator"/>: answers from <paramref name="answer"/> without any network call and records the inputs.</summary>
public class TestInsightGenerator(
	Func<AiMatchInput, IReadOnlyList<AiFindingDraft>>? answer = null,
	InsightGeneratorStatus status = InsightGeneratorStatus.Generated,
	bool isConfigured = true) : IInsightGenerator
{
	#region Public Properties

	/// <inheritdoc />
	public bool IsConfigured { get; } = isConfigured;

	/// <inheritdoc />
	public string Version { get; set; } = "test/v1";

	/// <summary>Every input this fake was asked about.</summary>
	public List<AiMatchInput> Inputs { get; } = [];

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<InsightGeneratorResult> GenerateAsync(AiMatchInput input, CancellationToken cancellationToken)
	{
		Inputs.Add(input);
		return Task.FromResult(new InsightGeneratorResult(status, answer?.Invoke(input) ?? []));
	}

	#endregion
}
