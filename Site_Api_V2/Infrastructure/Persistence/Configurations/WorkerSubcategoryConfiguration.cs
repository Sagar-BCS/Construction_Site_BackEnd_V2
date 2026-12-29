using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkerSubcategoryConfiguration : IEntityTypeConfiguration<WorkerSubcategory>
{
    public void Configure(EntityTypeBuilder<WorkerSubcategory> builder)
    {
        builder.ToTable("WorkerSubcategories", "dbo");

        builder.HasKey(s => s.SubcategoryId);
        builder.Property(s => s.SubcategoryId).ValueGeneratedOnAdd();

        builder.Property(s => s.SubcategoryName).HasMaxLength(100).IsRequired();
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(s => s.SubcategoryName)
            .IsUnique()
            .HasDatabaseName("UQ_WorkerSubcategories_Name");
    }
}
