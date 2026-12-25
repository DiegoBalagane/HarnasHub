namespace HarnasHub.Api.Common;

/// <summary>Names of the rate-limiting policies registered in <c>Program.cs</c>.</summary>
public static class RateLimitPolicies
{
	#region Public Fields

	/// <summary>Strict per-IP policy for sign-in and session-refresh endpoints.</summary>
	public const string Auth = "auth";

	/// <summary>Demo uploads and analyses.</summary>
	public const string Demo = "demo";

	/// <summary>AI report generation, which costs money per call.</summary>
	public const string Ai = "ai";

	/// <summary>FACEIT linking, syncing and demo downloads.</summary>
	public const string Faceit = "faceit";

	/// <summary>Exports that read many timelines.</summary>
	public const string Export = "export";

	#endregion
}
