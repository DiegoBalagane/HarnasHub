using HarnasHub.Application.Features.Calendar.CreateEvent;
using HarnasHub.Application.Features.Calendar.UpdateEvent;
using HarnasHub.Application.Features.Nades.AddNade;
using HarnasHub.Application.Features.OpponentNotes.AddOpponentNote;
using HarnasHub.Application.Features.OpponentNotes.UpdateOpponentNote;
using HarnasHub.Application.Features.Results.AddResult;
using HarnasHub.Application.Features.Results.UpdateResult;
using HarnasHub.Application.Features.TrainingMaterials.AddMaterial;
using FluentValidation;
using Xunit;

namespace HarnasHub.Tests.Application.Common;

public class LinkRulesTests
{
	#region Public Methods

	[Theory]
	[InlineData("https://example.com/a", true, true)]
	[InlineData("HTTP://example.com", true, true)]
	[InlineData("steam://connect/1.2.3.4:27015", false, true)]
	[InlineData("javascript:alert(1)", false, false)]
	[InlineData("data:text/html,x", false, false)]
	[InlineData("file:///etc/passwd", false, false)]
	public void Validators_accept_only_the_allowed_schemes(string url, bool web, bool calendar)
	{
		Assert.Equal(web, Accepts(new AddResultCommandValidator(), "DemoUrl", url));
		Assert.Equal(web, Accepts(new UpdateResultCommandValidator(), "DemoUrl", url));
		Assert.Equal(web, Accepts(new AddMaterialCommandValidator(), "Url", url));
		Assert.Equal(web, Accepts(new AddNadeCommandValidator(), "YoutubeUrl", url));
		Assert.Equal(web, Accepts(new AddOpponentNoteCommandValidator(), "MaterialUrl", url));
		Assert.Equal(web, Accepts(new UpdateOpponentNoteCommandValidator(), "MaterialUrl", url));
		Assert.Equal(calendar, Accepts(new CreateEventCommandValidator(), "Url", url));
		Assert.Equal(calendar, Accepts(new UpdateEventCommandValidator(), "Url", url));
	}

	#endregion

	#region Private Methods

	/// <summary>Runs only the rules of one property on an otherwise empty command.</summary>
	private static bool Accepts<T>(IValidator<T> validator, string property, string url) where T : class
	{
		var command = (T)System.Runtime.CompilerServices.RuntimeHelpers.GetUninitializedObject(typeof(T));
		typeof(T).GetProperty(property)!.SetValue(command, url);
		var context = ValidationContext<T>.CreateWithOptions(command, options => options.IncludeProperties(property));

		return validator.Validate(context).IsValid;
	}

	#endregion
}
