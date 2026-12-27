using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="TrainingAgendaItem"/>.</summary>
public class TrainingAgendaItemConfiguration : IEntityTypeConfiguration<TrainingAgendaItem>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<TrainingAgendaItem> builder)
	{
		builder.ToTable("TrainingAgendaItems");
		builder.HasKey(i => i.Id);

		builder.Property(i => i.Kind).HasConversion<string>().HasMaxLength(20);
		builder.Property(i => i.Title).IsRequired().HasMaxLength(200);

		builder.HasIndex(i => i.EventId);
	}

	#endregion
}
