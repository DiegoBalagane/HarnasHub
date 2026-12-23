#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="MatchInsightRating"/>.</summary>
public class MatchInsightRatingConfiguration : IEntityTypeConfiguration<MatchInsightRating>
{
	#region Public Methods

	/// <inheritdoc />
	public void Configure(EntityTypeBuilder<MatchInsightRating> builder)
	{
		builder.ToTable("MatchInsightRatings");
		builder.HasKey(r => r.Id);
		builder.Property(r => r.InsightCode).HasMaxLength(64);
		builder.Property(r => r.Comment).HasMaxLength(1000);
		builder.Property(r => r.InsightTone).HasMaxLength(16);
		builder.Property(r => r.InsightTitle).HasMaxLength(200);
		builder.Property(r => r.InsightDetail).HasMaxLength(2000);

		// One verdict per insight and rater; added findings have a null code, which PostgreSQL never treats as a duplicate.
		builder.HasIndex(r => new { r.MatchResultId, r.RatedByUserId, r.InsightCode }).IsUnique();
	}

	#endregion
}
