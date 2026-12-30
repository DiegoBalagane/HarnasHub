using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TacticStep"/>.</summary>
public class TacticStepConfiguration : IEntityTypeConfiguration<TacticStep>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<TacticStep> builder)
	{
		builder.ToTable("TacticSteps");
		builder.HasKey(s => s.Id);

		builder.Property(s => s.Phase).HasConversion<string>().HasMaxLength(20);
		builder.Property(s => s.Title).HasMaxLength(80);
		builder.Property(s => s.Description).HasMaxLength(500);

		builder.HasMany(s => s.Positions)
			.WithOne()
			.HasForeignKey(p => p.StepId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasMany(s => s.Throws)
			.WithOne()
			.HasForeignKey(t => t.StepId)
			.OnDelete(DeleteBehavior.Cascade);

		builder.HasMany(s => s.Points)
			.WithOne()
			.HasForeignKey(p => p.StepId)
			.OnDelete(DeleteBehavior.Cascade);
	}

	#endregion
}
