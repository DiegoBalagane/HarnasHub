using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="VoiceTrack"/>.</summary>
public class VoiceTrackConfiguration : IEntityTypeConfiguration<VoiceTrack>
{
	#region Public Methods

	/// <summary>Maps the table; one person has one track in a recording.</summary>
	public void Configure(EntityTypeBuilder<VoiceTrack> builder)
	{
		builder.ToTable("VoiceTracks");
		builder.HasKey(t => t.Id);

		builder.Property(t => t.Alias).HasMaxLength(50);
		builder.Property(t => t.ObjectKey).HasMaxLength(300);

		builder.HasOne<VoiceRecording>().WithMany().HasForeignKey(t => t.RecordingId).OnDelete(DeleteBehavior.Cascade);
		// Restricted, because removing a speaker must not silently drop rows that still point at files.
		builder.HasOne<VoiceSpeaker>().WithMany().HasForeignKey(t => t.SpeakerId).OnDelete(DeleteBehavior.Restrict);
		builder.HasIndex(t => new { t.RecordingId, t.SpeakerId }).IsUnique();
	}

	#endregion
}
