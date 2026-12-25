#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="ProPlayerRole"/>.</summary>
public class ProPlayerRoleConfiguration : IEntityTypeConfiguration<ProPlayerRole>
{
	#region Public Methods

	/// <inheritdoc />
	public void Configure(EntityTypeBuilder<ProPlayerRole> builder)
	{
		builder.ToTable("ProPlayerRoles");
		builder.HasKey(r => r.Id);
		builder.Property(r => r.Scope).IsRequired().HasMaxLength(20);
		builder.Property(r => r.Role).HasConversion<string>().HasMaxLength(20);
		builder.HasIndex(r => new { r.PlayerKey, r.Scope }).IsUnique();
	}

	#endregion
}
