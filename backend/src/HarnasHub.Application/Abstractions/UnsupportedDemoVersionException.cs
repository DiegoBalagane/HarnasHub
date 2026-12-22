namespace HarnasHub.Application.Abstractions;

/// <summary>Thrown by <see cref="IDemoParser"/> when a demo comes from a CS2 build newer than the parser library can read,
/// so the failure isn't mistaken for a damaged or wrong file.</summary>
public sealed class UnsupportedDemoVersionException(int networkProtocol, Exception innerException)
	: Exception($"Demo network protocol {networkProtocol} is newer than the parser supports", innerException)
{
	#region Public Properties

	/// <summary>The demo's network protocol version, taken from its server info.</summary>
	public int NetworkProtocol { get; } = networkProtocol;

	#endregion
}
