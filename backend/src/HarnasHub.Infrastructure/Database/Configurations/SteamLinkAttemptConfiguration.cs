using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="SteamLinkAttempt"/>.</summary>
public class SteamLinkAttemptConfiguration : IEntityTypeConfiguration<SteamLinkAttempt>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<SteamLinkAttempt> builder)
	{
		builder.ToTable("SteamLinkAttempts");
		builder.HasKey(a => a.Id);

		builder.Property(a => a.NonceHash).IsRequired().HasMaxLength(64);
		builder.HasIndex(a => a.UserId).IsUnique();
		builder.HasOne<User>().WithMany().HasForeignKey(a => a.UserId).OnDelete(DeleteBehavior.Cascade);
	}

	#endregion
}
