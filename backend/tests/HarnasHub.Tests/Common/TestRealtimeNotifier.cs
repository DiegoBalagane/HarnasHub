using HarnasHub.Application.Abstractions;

namespace HarnasHub.Tests.Common;

/// <summary>Stub <see cref="IRealtimeNotifier"/> recording the topics a handler pushed.</summary>
public class TestRealtimeNotifier : IRealtimeNotifier
{
	#region Public Properties

	public List<string> Topics { get; } = [];

	/// <summary>Users passed to <see cref="Disconnect"/>.</summary>
	public List<Guid> Disconnected { get; } = [];

	#endregion

	#region Public Methods

	public Task NotifyAsync(string topic, CancellationToken cancellationToken = default)
	{
		// Background work notifies from its own thread.
		lock (Topics)
		{
			Topics.Add(topic);
		}

		return Task.CompletedTask;
	}

	public void Disconnect(Guid userId) => Disconnected.Add(userId);

	#endregion
}
