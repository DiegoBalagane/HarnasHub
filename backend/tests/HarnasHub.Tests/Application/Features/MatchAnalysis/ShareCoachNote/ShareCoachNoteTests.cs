#region Usings

using HarnasHub.Application.Features.MatchAnalysis.GetCoachNotes;
using HarnasHub.Application.Features.MatchAnalysis.GetInsightRatings;
using HarnasHub.Application.Features.MatchAnalysis.Shared;
using HarnasHub.Application.Features.MatchAnalysis.ShareCoachNote;
using HarnasHub.Core.Entities;
using HarnasHub.Tests.Common;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

#endregion

namespace HarnasHub.Tests.Application.Features.MatchAnalysis.ShareCoachNote;

public class ShareCoachNoteTests
{
	#region Private Fields

	private readonly TestApplicationDbContext _db = TestApplicationDbContext.Create();
	private readonly TestFileStorage _storage = new();
	private readonly Guid _matchId = Guid.NewGuid();

	#endregion

	#region Public Methods

	[Fact]
	public async Task Players_should_read_a_finding_only_while_it_is_shared()
	{
		var note = await AddAsync(insightCode: null, "Za późne rotacje");
		await AddAsync(insightCode: null, "Tylko dla sztabu");

		Assert.Empty(await NotesAsync());
		await ShareAsync(note, true);
		Assert.Equal("Za późne rotacje", Assert.Single(await NotesAsync()).Text);
		var staff = await new GetInsightRatingsHandler(_db, new TestCurrentUserService(Guid.NewGuid()), _storage)
			.Handle(new GetInsightRatingsQuery(_matchId), CancellationToken.None);
		Assert.Equal([true, false], staff.Value.Select(r => r.IsShared));

		await ShareAsync(note, false);
		Assert.Empty(await NotesAsync());
	}

	[Fact]
	public async Task A_verdict_on_an_automatic_insight_cannot_be_shared()
	{
		var rating = await AddAsync("pistols", "nie zgadzam się");

		var result = await ShareAsync(rating, true);

		Assert.Equal(MatchAnalysisErrors.RatingNotFound, result.FirstError);
		Assert.Empty(await NotesAsync());
	}

	#endregion

	#region Private Methods

	private Task<ErrorOr.ErrorOr<ErrorOr.Success>> ShareAsync(Guid ratingId, bool shared) =>
		new ShareCoachNoteHandler(_db, _storage, NullLogger<ShareCoachNoteHandler>.Instance)
			.Handle(new ShareCoachNoteCommand(_matchId, ratingId, shared), CancellationToken.None);

	private async Task<IReadOnlyList<CoachNoteDto>> NotesAsync() =>
		(await new GetCoachNotesHandler(_db, _storage).Handle(new GetCoachNotesQuery(_matchId), CancellationToken.None)).Value;

	private async Task<Guid> AddAsync(string? insightCode, string comment)
	{
		var rating = new MatchInsightRating
		{
			Id = Guid.NewGuid(),
			MatchResultId = _matchId,
			InsightCode = insightCode,
			Comment = comment,
			CreatedAtUtc = DateTime.UtcNow,
		};
		_db.MatchInsightRatings.Add(rating);
		await _db.SaveChangesAsync();
		return rating.Id;
	}

	#endregion
}
