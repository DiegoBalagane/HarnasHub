#region Usings

using HarnasHub.Application.Common;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Common;

public class RetiredStorageKeysTests
{
	#region Public Methods

	[Fact]
	public void Retired_report_keys_keep_the_shape_the_files_were_written_under()
	{
		var id = Guid.Parse("0f8fad5b-d9cb-469f-a165-70867728950e");

		Assert.Equal("matches/0f8fad5b-d9cb-469f-a165-70867728950e/ai-insights.json", StorageKeys.RetiredMatchReport(id));
		// SHA-256 of "abc".
		Assert.Equal(
			"opponents/ai-summary/ba7816bf8f01cfea414140de5dae2223b00361a396177a9cb410ff61f20015ad.json",
			StorageKeys.RetiredOpponentSummary("abc"));
	}

	#endregion
}
