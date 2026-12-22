#region Usings

using ErrorOr;

#endregion

namespace HarnasHub.Application.Common.Demos;

/// <summary>Demo file errors shared by every slice that parses demos.</summary>
public static class DemoErrors
{
	#region Public Properties

	/// <summary>The demo comes from a CS2 version the parser can't read yet; the file itself is fine.</summary>
	public static Error UnsupportedVersion => Error.Validation(
		"Demos.UnsupportedVersion",
		"Ta demka pochodzi z nowszej wersji CS2, której parser w aplikacji jeszcze nie obsługuje. Plik nie jest uszkodzony — potrzebna jest aktualizacja aplikacji.");

	#endregion
}
