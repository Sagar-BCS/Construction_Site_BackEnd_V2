using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkSchedulePresetConfiguration : IEntityTypeConfiguration<WorkSchedulePreset>
{
    public void Configure(EntityTypeBuilder<WorkSchedulePreset> builder)
    {
        builder.ToTable("WorkSchedulePresets", "dbo");

        builder.HasKey(p => p.PresetId);
        builder.Property(p => p.PresetId).ValueGeneratedOnAdd();

        builder.Property(p => p.Label).HasMaxLength(30).IsRequired();
        builder.Property(p => p.StartTime).HasColumnType("time(0)").IsRequired();
        builder.Property(p => p.EndTime).HasColumnType("time(0)").IsRequired();
        builder.Property(p => p.UserId).HasMaxLength(50);
        builder.Property(p => p.IsDefault).HasDefaultValue(false).IsRequired();
        builder.Property(p => p.DisplayOrder).HasDefaultValue(0).IsRequired();
        builder.Property(p => p.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(p => p.User)
            .WithMany()
            .HasForeignKey(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(p => p.Site)
            .WithMany()
            .HasForeignKey(p => p.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(p => new { p.UserId, p.SiteId, p.DisplayOrder })
            .HasDatabaseName("IX_WorkSchedulePresets_UserId_SiteId_Order");
    }
}
