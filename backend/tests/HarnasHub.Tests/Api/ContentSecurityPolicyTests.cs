#region Usings

using HarnasHub.Api.Common;

#endregion

namespace HarnasHub.Tests.Api;

/// <summary>The browser must be allowed to stream videos from the object store.</summary>
public class ContentSecurityPolicyTests
{
	#region Public Methods

	[Fact]
	public void Videos_may_come_from_the_app_a_local_preview_and_the_object_store()
	{
		var policy = ContentSecurityPolicy.Build("https://store.example.com/some/path");

		Assert.Contains("media-src 'self' blob: https://store.example.com;", policy);
		Assert.Contains("connect-src 'self' https://store.example.com;", policy);
	}

	[Theory]
	[InlineData(null)]
	[InlineData("")]
	public void Without_an_object_store_no_foreign_origin_appears(string? endpoint)
	{
		Assert.Contains("media-src 'self' blob:;", ContentSecurityPolicy.Build(endpoint));
	}

	#endregion
}
