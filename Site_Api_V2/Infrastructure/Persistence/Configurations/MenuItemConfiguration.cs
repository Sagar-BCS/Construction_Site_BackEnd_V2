using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class MenuItemConfiguration : IEntityTypeConfiguration<MenuItem>
{
    public void Configure(EntityTypeBuilder<MenuItem> builder)
    {
        builder.ToTable("MenuItems", "dbo");

        builder.HasKey(m => m.Id);
        builder.Property(m => m.Id).ValueGeneratedOnAdd();

        builder.Property(m => m.Title).HasMaxLength(100).IsRequired();
        builder.Property(m => m.Route).HasMaxLength(200).IsRequired();
        builder.Property(m => m.Icon).HasMaxLength(100).IsRequired();
        builder.Property(m => m.Roles).HasMaxLength(200).IsRequired();
        builder.Property(m => m.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(m => m.GroupName).HasMaxLength(50);
        builder.Property(m => m.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasIndex(m => m.Route).IsUnique().HasDatabaseName("UQ_MenuItems_Route");
        builder.HasIndex(m => new { m.IsActive, m.DisplayOrder }).HasDatabaseName("IX_MenuItems_IsActive_DisplayOrder");
    }
}
