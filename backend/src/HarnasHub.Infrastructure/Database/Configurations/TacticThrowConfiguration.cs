using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TacticThrow"/>; the lineup lives in the same table.</summary>
public class TacticThrowConfiguration : IEntityTypeConfiguration<TacticThrow>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<TacticThrow> builder)
	{
		builder.ToTable("TacticThrows");
		builder.HasKey(t => t.Id);

		builder.Property(t => t.Type).HasConversion<string>().HasMaxLength(20);
		builder.Property(t => t.Purpose).HasMaxLength(200);

		builder.OwnsOne(t => t.Lineup, lineup => lineup.Property(l => l.Movement).HasConversion<string>().HasMaxLength(20));
	}

	#endregion
}
