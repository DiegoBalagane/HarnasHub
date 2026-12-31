using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="PlaybookRule"/> — one rule per topic and map, and one general rule per topic.
/// Two filtered indexes, because a unique index never treats two empty maps as equal.</summary>
public class PlaybookRuleConfiguration : IEntityTypeConfiguration<PlaybookRule>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<PlaybookRule> builder)
	{
		builder.ToTable("PlaybookRules");
		builder.HasKey(r => r.Id);

		builder.Property(r => r.MapName).HasConversion<string>().HasMaxLength(20);
		builder.Property(r => r.Topic).HasConversion<string>().HasMaxLength(20);
		builder.Property(r => r.Text).HasMaxLength(1000);

		builder.HasIndex(r => new { r.MapName, r.Topic })
			.IsUnique()
			.HasFilter("\"MapName\" IS NOT NULL");
		builder.HasIndex(r => r.Topic)
			.IsUnique()
			.HasFilter("\"MapName\" IS NULL");
	}

	#endregion
}
