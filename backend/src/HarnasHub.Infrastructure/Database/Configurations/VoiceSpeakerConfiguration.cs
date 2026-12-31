using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="VoiceSpeaker"/>.</summary>
public class VoiceSpeakerConfiguration : IEntityTypeConfiguration<VoiceSpeaker>
{
	#region Public Methods

	/// <summary>Maps the table and the unique Discord id.</summary>
	public void Configure(EntityTypeBuilder<VoiceSpeaker> builder)
	{
		builder.ToTable("VoiceSpeakers");
		builder.HasKey(s => s.Id);

		builder.Property(s => s.DiscordId).IsRequired().HasMaxLength(32);
		builder.Property(s => s.DiscordName).IsRequired().HasMaxLength(100);
		builder.Property(s => s.Alias).HasMaxLength(50);

		builder.HasIndex(s => s.DiscordId).IsUnique();
	}

	#endregion
}
