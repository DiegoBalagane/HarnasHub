#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="ProTeamBenchmark"/>.</summary>
public class ProTeamBenchmarkConfiguration : IEntityTypeConfiguration<ProTeamBenchmark>
{
	#region Public Methods

	/// <inheritdoc />
	public void Configure(EntityTypeBuilder<ProTeamBenchmark> builder)
	{
		builder.ToTable("ProTeamBenchmarks");
		builder.HasKey(b => b.Id);
		builder.Property(b => b.MapName).HasConversion<string>().HasMaxLength(20);
		builder.Property(b => b.Side).HasConversion<string>().HasMaxLength(2);
		builder.Property(b => b.Measure).IsRequired().HasMaxLength(32);
		builder.Property(b => b.Variant).IsRequired().HasMaxLength(16);
	}

	#endregion
}
