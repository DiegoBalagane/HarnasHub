#region Usings

using HarnasHub.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

#endregion

namespace HarnasHub.Infrastructure.Database.Configurations;

/// <summary>EF Core mapping for <see cref="RoundModelVersion"/>.</summary>
public class RoundModelVersionConfiguration : IEntityTypeConfiguration<RoundModelVersion>
{
	#region Public Methods

	/// <summary>Maps the table; a filtered unique index lets at most one version be active.</summary>
	public void Configure(EntityTypeBuilder<RoundModelVersion> builder)
	{
		builder.ToTable("RoundModelVersions");
		builder.HasKey(v => v.Id);

		builder.Property(v => v.EvaluationJson).IsRequired();
		builder.Property(v => v.SplitJson).IsRequired();

		builder.HasIndex(v => v.Number).IsUnique();
		builder.HasIndex(v => v.IsActive).IsUnique().HasFilter("\"IsActive\"");
	}

	#endregion
}
