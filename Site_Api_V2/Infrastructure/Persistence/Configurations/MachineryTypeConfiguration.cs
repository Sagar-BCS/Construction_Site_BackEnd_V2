using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class MachineryTypeConfiguration : IEntityTypeConfiguration<MachineryType>
{
    public void Configure(EntityTypeBuilder<MachineryType> builder)
    {
        builder.ToTable("MachineryTypes", "dbo");

        builder.HasKey(t => t.MachineryTypeId);
        builder.Property(t => t.MachineryTypeId).ValueGeneratedOnAdd();

        builder.Property(t => t.TypeName).HasMaxLength(100).IsRequired();
        builder.Property(t => t.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(t => t.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasIndex(t => t.TypeName)
            .IsUnique()
            .HasDatabaseName("UQ_MachineryTypes_TypeName");
    }
}
