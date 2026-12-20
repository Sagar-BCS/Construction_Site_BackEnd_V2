using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkScheduleConfiguration : IEntityTypeConfiguration<WorkSchedule>
{
    public void Configure(EntityTypeBuilder<WorkSchedule> builder)
    {
        builder.ToTable("WorkSchedules", "dbo");

        builder.HasKey(ws => ws.ScheduleId);
        builder.Property(ws => ws.ScheduleId).ValueGeneratedOnAdd();

        builder.Property(ws => ws.ScheduleDate).HasColumnType("date").IsRequired();
        builder.Property(ws => ws.StartTime).HasColumnType("time(0)").IsRequired();
        builder.Property(ws => ws.EndTime).HasColumnType("time(0)").IsRequired();
        builder.Property(ws => ws.CreatedBy).HasMaxLength(50);
        builder.Property(ws => ws.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(ws => ws.Site)
            .WithMany(s => s.WorkSchedules)
            .HasForeignKey(ws => ws.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(ws => new { ws.SiteId, ws.ScheduleDate })
            .IsUnique()
            .HasDatabaseName("UQ_WorkSchedules_SiteId_ScheduleDate");
    }
}
