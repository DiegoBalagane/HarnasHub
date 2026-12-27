using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="NadeSkill"/> — one row per member and grenade.</summary>
public class NadeSkillConfiguration : IEntityTypeConfiguration<NadeSkill>
{
	#region Public Methods

	public void Configure(EntityTypeBuilder<NadeSkill> builder)
	{
		builder.ToTable("NadeSkills");
		builder.HasKey(s => s.Id);

		builder.Property(s => s.Level).HasConversion<string>().HasMaxLength(20);

		builder.HasIndex(s => new { s.NadeEntryId, s.UserId }).IsUnique();
	}

	#endregion
}
