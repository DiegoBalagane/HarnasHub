using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="ReadReceipt"/> — one per member and target.</summary>
public class ReadReceiptConfiguration : IEntityTypeConfiguration<ReadReceipt>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<ReadReceipt> builder)
	{
		builder.ToTable("ReadReceipts");
		builder.HasKey(r => r.Id);

		builder.Property(r => r.Kind).HasConversion<string>().HasMaxLength(20);

		builder.HasIndex(r => new { r.Kind, r.TargetId, r.UserId }).IsUnique();
	}

	#endregion
}
