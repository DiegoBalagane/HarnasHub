using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TacticStepPosition"/>.</summary>
public class TacticStepPositionConfiguration : IEntityTypeConfiguration<TacticStepPosition>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<TacticStepPosition> builder)
	{
		builder.ToTable("TacticStepPositions");
		builder.HasKey(p => new { p.StepId, p.Slot });

		builder.Property(p => p.Path).IsRequired();
		builder.Property(p => p.Note).HasMaxLength(200);
	}

	#endregion
}
