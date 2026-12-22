#region Usings

using System.Text.RegularExpressions;

#endregion

namespace HarnasHub.Application.Features.MatchAnalysis.ExportInsightRatings;

/// <summary>Best-effort removal of identities from coach-written text: links, SteamIDs, Discord mentions and every known
/// name, including simple Polish case endings. A nickname the app has never seen cannot be recognised.</summary>
public class FreeTextAnonymizer
{
	#region Private Fields

	private const string PlayerMask = "[gracz]";
	private const string OpponentMask = "[rywal]";
	private const string IdMask = "[id]";
	private const string LinkMask = "[link]";

	private static readonly Regex Links = new(@"(https?://|www\.)\S+", RegexOptions.IgnoreCase);
	private static readonly Regex Ids = new(@"STEAM_\d:\d:\d+|\[U:\d:\d+\]|<@!?\d+>|\d{15,20}", RegexOptions.IgnoreCase);

	private readonly List<(Regex Pattern, string Mask)> _names;

	#endregion

	#region Public Constructors

	/// <summary>Builds the patterns, longest name first so a short nick can't split a longer one.</summary>
	public FreeTextAnonymizer(IEnumerable<string?> players, IEnumerable<string?> opponents)
	{
		_names = Clean(players).Select(n => (Name: n, Mask: PlayerMask))
			.Concat(Clean(opponents).Select(n => (Name: n, Mask: OpponentMask)))
			.OrderByDescending(n => n.Name.Length)
			.Select(n => (Pattern(n.Name), n.Mask))
			.ToList();
	}

	#endregion

	#region Public Methods

	/// <summary>Returns the text with every recognised identity replaced by a placeholder.</summary>
	public string Scrub(string text)
	{
		var result = Ids.Replace(Links.Replace(text, LinkMask), IdMask);
		return _names.Aggregate(result, (current, name) => name.Pattern.Replace(current, name.Mask));
	}

	#endregion

	#region Private Methods

	private static IEnumerable<string> Clean(IEnumerable<string?> names) =>
		names.Where(n => !string.IsNullOrWhiteSpace(n)).Select(n => n!.Trim()).Where(n => n.Length > 1).Distinct(StringComparer.OrdinalIgnoreCase);

	private static Regex Pattern(string name)
	{
		var body = Regex.Escape(name);
		if (name.Length >= 3)
		{
			body += @"(?:['’]?\p{L}{1,4})?";
		}

		if (name.Length >= 4 && "aeioy".Contains(char.ToLowerInvariant(name[^1])))
		{
			// "Kuba" is also written "Kuby", "Kubie", "Kubą": keep the stem and accept another ending.
			body = $@"(?:{body}|{Regex.Escape(name[..^1])}\p{{L}}{{1,4}})";
		}

		return new Regex($@"(?<![\p{{L}}\p{{N}}_]){body}(?![\p{{L}}\p{{N}}_])", RegexOptions.IgnoreCase | RegexOptions.CultureInvariant);
	}

	#endregion
}
