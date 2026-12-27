using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="PlayerGoal"/>.</summary>
public class PlayerGoalConfiguration : IEntityTypeConfiguration<PlayerGoal>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<PlayerGoal> builder)
	{
		builder.ToTable("PlayerGoals");
		builder.HasKey(g => g.Id);

		builder.Property(g => g.Metric).HasConversion<string>().HasMaxLength(20);

		builder.HasIndex(g => new { g.UserId, g.Metric }).IsUnique();
	}

	#endregion
}
