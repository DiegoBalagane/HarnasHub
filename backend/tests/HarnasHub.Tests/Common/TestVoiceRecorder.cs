using ErrorOr;
using HarnasHub.Application.Abstractions;

namespace HarnasHub.Tests.Common;

/// <summary>Stub <see cref="IVoiceRecorder"/> with a fixed status and results, recording who started what.</summary>
public class TestVoiceRecorder : IVoiceRecorder
{
	#region Public Properties

	public VoiceRecorderStatus Status { get; set; } = new(false, false, null, null, []);

	/// <summary>What <see cref="StartAsync"/> returns.</summary>
	public ErrorOr<Guid> StartResult { get; set; } = Guid.NewGuid();

	/// <summary>What <see cref="StopAsync"/> returns.</summary>
	public ErrorOr<Success> StopResult { get; set; } = Result.Success;

	/// <summary>Channel and person of every start.</summary>
	public List<(string ChannelId, Guid UserId)> Started { get; } = [];

	/// <summary>Number of stops.</summary>
	public int Stopped { get; private set; }

	#endregion

	#region Public Methods

	/// <inheritdoc />
	public Task<ErrorOr<Guid>> StartAsync(string channelId, Guid startedByUserId, CancellationToken cancellationToken)
	{
		Started.Add((channelId, startedByUserId));
		return Task.FromResult(StartResult);
	}

	/// <inheritdoc />
	public Task<ErrorOr<Success>> StopAsync(CancellationToken cancellationToken)
	{
		Stopped++;
		return Task.FromResult(StopResult);
	}

	#endregion
}
