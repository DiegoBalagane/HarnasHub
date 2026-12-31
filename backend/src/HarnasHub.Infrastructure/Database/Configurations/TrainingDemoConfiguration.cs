#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TrainingDemo"/>.</summary>
public class TrainingDemoConfiguration : IEntityTypeConfiguration<TrainingDemo>
{
	#region Public Methods

	/// <summary>Maps the table and the two unique indexes that reject a repeated file or game.</summary>
	public void Configure(EntityTypeBuilder<TrainingDemo> builder)
	{
		builder.ToTable("TrainingDemos");
		builder.HasKey(d => d.Id);

		builder.Property(d => d.MapName).HasConversion<string>().HasMaxLength(20);
		builder.Property(d => d.RawMapName).HasMaxLength(64);
		builder.Property(d => d.Source).IsRequired().HasMaxLength(100);
		builder.Property(d => d.FileName).HasMaxLength(200);
		builder.Property(d => d.TimelineObjectKey).IsRequired().HasMaxLength(300);
		builder.Property(d => d.ContentHash).IsRequired().HasMaxLength(64);
		builder.Property(d => d.GameSignature).IsRequired().HasMaxLength(64);
		builder.Property(d => d.SeriesKey).IsRequired().HasMaxLength(64);

		builder.Property(d => d.PlayerMetricsJson).HasColumnType("text");
		builder.Property(d => d.TeamStatsJson).HasColumnType("text");

		builder.HasIndex(d => d.ContentHash).IsUnique();
		builder.HasIndex(d => d.GameSignature).IsUnique();
	}

	#endregion
}
