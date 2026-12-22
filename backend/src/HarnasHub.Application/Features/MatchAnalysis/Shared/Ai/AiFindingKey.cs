#region Usings

using System.Security.Cryptography;
using System.Text;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.Shared.Ai;

/// <summary>The insight code of a model-written finding, so it can be rated like a rule-based insight.</summary>
public static class AiFindingKey
{
	#region Public Fields

	/// <summary>Start of every AI finding code.</summary>
	public const string Prefix = "ai-";

	#endregion

	#region Public Methods

	/// <summary>Code derived from the player, type and text; a rewritten finding gets a new one.</summary>
	public static string Create(string steamId64, string type, string text) =>
		Prefix + Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes($"{steamId64}|{type}|{text}")))[..24];

	#endregion
}
