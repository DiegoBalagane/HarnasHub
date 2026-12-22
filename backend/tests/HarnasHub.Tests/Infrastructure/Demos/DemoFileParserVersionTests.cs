#region Usings

using HarnasHub.Infrastructure.Demos;
using Xunit;

#endregion

namespace HarnasHub.Tests.Infrastructure.Demos;

public class DemoFileParserVersionTests
{
	#region Public Methods

	[Theory]
	[InlineData(null, false)]
	[InlineData(14197, false)]
	[InlineData(14198, true)]
	public void Should_flag_only_protocols_newer_than_the_verified_one(int? protocol, bool expected) =>
		Assert.Equal(expected, DemoFileParser.IsNewerThanSupported(protocol));

	#endregion
}
