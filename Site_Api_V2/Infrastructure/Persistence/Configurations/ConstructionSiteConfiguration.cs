using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class ConstructionSiteConfiguration : IEntityTypeConfiguration<ConstructionSite>
{
    public void Configure(EntityTypeBuilder<ConstructionSite> builder)
    {
        builder.ToTable("ConstructionSites", "dbo");

        builder.HasKey(s => s.SiteId);
        builder.Property(s => s.SiteId).ValueGeneratedOnAdd();

        builder.Property(s => s.SiteName).HasMaxLength(200).IsRequired();
        builder.Property(s => s.Location).HasMaxLength(300).IsRequired();
        builder.Property(s => s.GoogleMapsUrl).HasMaxLength(1000);
        builder.Property(s => s.Latitude).HasPrecision(9, 6);
        builder.Property(s => s.Longitude).HasPrecision(9, 6);
        builder.Property(s => s.Description).HasMaxLength(1000);
        builder.Property(s => s.SupervisorId).HasMaxLength(50);
        builder.Property(s => s.CreatedBy).HasMaxLength(50);
        builder.Property(s => s.CreatedTime).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();
        builder.Property(s => s.ModifiedBy).HasMaxLength(50);
        builder.Property(s => s.IsActive).HasDefaultValue(true).IsRequired();

        builder.HasOne(s => s.Supervisor)
            .WithMany()
            .HasForeignKey(s => s.SupervisorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.IsActive, s.SiteName }).HasDatabaseName("IX_ConstructionSites_IsActive_SiteName");
        builder.HasIndex(s => s.SupervisorId).HasDatabaseName("IX_ConstructionSites_SupervisorId");
    }
}
