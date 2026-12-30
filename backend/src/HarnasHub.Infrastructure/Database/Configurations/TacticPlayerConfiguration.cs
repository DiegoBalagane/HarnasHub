using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TacticPlayer"/>.</summary>
public class TacticPlayerConfiguration : IEntityTypeConfiguration<TacticPlayer>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<TacticPlayer> builder)
	{
		builder.ToTable("TacticPlayers");
		builder.HasKey(p => new { p.TacticId, p.Slot });

		builder.Property(p => p.Label).HasMaxLength(40);
		builder.Property(p => p.Task).HasMaxLength(300);
		builder.Property(p => p.AssignedRole).HasConversion<string>().HasMaxLength(20);
	}

	#endregion
}
