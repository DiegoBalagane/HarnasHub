using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="VoiceRecording"/>.</summary>
public class VoiceRecordingConfiguration : IEntityTypeConfiguration<VoiceRecording>
{
	#region Public Methods

	/// <summary>Maps the table; the event, matches and starter are loose links.</summary>
	public void Configure(EntityTypeBuilder<VoiceRecording> builder)
	{
		builder.ToTable("VoiceRecordings");
		builder.HasKey(r => r.Id);

		builder.Property(r => r.ChannelId).IsRequired().HasMaxLength(32);
		builder.Property(r => r.ChannelName).IsRequired().HasMaxLength(100);
		builder.Property(r => r.Status).HasConversion<string>().HasMaxLength(20);
		builder.Property(r => r.EndReason).HasConversion<string>().HasMaxLength(20);
		builder.Property(r => r.NoticeMessageId).HasMaxLength(32);

		builder.HasIndex(r => r.StartedAtUtc);
		builder.HasIndex(r => r.EventId);
	}

	#endregion
}
