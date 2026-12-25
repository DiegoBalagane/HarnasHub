#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="ProBenchmark"/>.</summary>
public class ProBenchmarkConfiguration : IEntityTypeConfiguration<ProBenchmark>
{
	#region Public Methods

	/// <inheritdoc />
	public void Configure(EntityTypeBuilder<ProBenchmark> builder)
	{
		builder.ToTable("ProBenchmarks");
		builder.HasKey(b => b.Id);
		builder.Property(b => b.MapName).HasConversion<string>().HasMaxLength(20);
		builder.Property(b => b.Side).HasConversion<string>().HasMaxLength(2);
		builder.Property(b => b.Role).HasConversion<string>().HasMaxLength(20);
		builder.Property(b => b.Variant).IsRequired().HasMaxLength(32);
	}

	#endregion
}
