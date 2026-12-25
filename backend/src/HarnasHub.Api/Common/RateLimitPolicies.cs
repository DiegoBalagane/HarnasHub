namespace HarnasHub.Api.Common;

/// <summary>Names of the rate-limiting policies registered in <c>Program.cs</c>.</summary>
public static class RateLimitPolicies
{
	#region Public Fields

	/// <summary>Strict per-caller policy for linking a Steam account.</summary>
	public const string Auth = "auth";

	/// <summary>Discord sign-in and its callback, per IP (the whole team may share one).</summary>
	public const string SignIn = "sign-in";

	/// <summary>Session refresh, per user.</summary>
	public const string SessionRefresh = "session-refresh";

	/// <summary>Demo uploads and analyses.</summary>
	public const string Demo = "demo";

	/// <summary>AI report generation, which costs money per call.</summary>
	public const string Ai = "ai";

	/// <summary>FACEIT linking, syncing and demo downloads.</summary>
	public const string Faceit = "faceit";

	/// <summary>Single FACEIT lookups (link preview, match prefill): cheaper than a sync, so their own, wider window.</summary>
	public const string FaceitLookup = "faceit-lookup";

	/// <summary>Exports that read many timelines.</summary>
	public const string Export = "export";

	#endregion
}
