#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="PlayerMatchMetric"/>.</summary>
public class PlayerMatchMetricConfiguration : IEntityTypeConfiguration<PlayerMatchMetric>
{
	#region Public Methods

	/// <inheritdoc />
	public void Configure(EntityTypeBuilder<PlayerMatchMetric> builder)
	{
		builder.ToTable("PlayerMatchMetrics");
		builder.HasKey(m => m.Id);
		builder.Property(m => m.Variant).HasMaxLength(32).IsRequired();

		// One row per metric: recomputing a match replaces rows instead of adding to them.
		builder.HasIndex(m => new { m.MatchResultId, m.SteamId64, m.Side, m.MetricId, m.Variant }).IsUnique();
		builder.HasIndex(m => m.SteamId64);
	}

	#endregion
}
