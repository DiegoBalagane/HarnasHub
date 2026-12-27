using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="RoundComment"/>.</summary>
public class RoundCommentConfiguration : IEntityTypeConfiguration<RoundComment>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<RoundComment> builder)
	{
		builder.ToTable("RoundComments");
		builder.HasKey(c => c.Id);

		builder.Property(c => c.Text).HasMaxLength(500).IsRequired();

		builder.HasIndex(c => new { c.MatchResultId, c.RoundNumber });
	}

	#endregion
}
