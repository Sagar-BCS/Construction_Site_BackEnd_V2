using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class MachineryLogSessionConfiguration : IEntityTypeConfiguration<MachineryLogSession>
{
    public void Configure(EntityTypeBuilder<MachineryLogSession> builder)
    {
        builder.ToTable("MachineryLogSessions", "dbo");

        builder.HasKey(s => s.SessionId);
        builder.Property(s => s.SessionId).ValueGeneratedOnAdd();

        builder.Property(s => s.OperatorName).HasMaxLength(150);
        builder.Property(s => s.LogDate).HasColumnType("date").IsRequired();
        builder.Property(s => s.LogStatus).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(s => s.WorkDescription).HasMaxLength(500);
        builder.Property(s => s.StartReading).HasPrecision(18, 2);
        builder.Property(s => s.EndReading).HasPrecision(18, 2);
        builder.Property(s => s.DieselAddedLiters).HasPrecision(18, 2);
        builder.Property(s => s.DieselCost).HasPrecision(18, 2);
        builder.Property(s => s.PhotoStorageKey).HasMaxLength(500);
        builder.Property(s => s.PhotoContentType).HasMaxLength(100);
        builder.Property(s => s.EndPhotoStorageKey).HasMaxLength(500);
        builder.Property(s => s.EndPhotoContentType).HasMaxLength(100);
        builder.Property(s => s.CreatedByUserId).HasMaxLength(50).IsRequired();
        builder.Property(s => s.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(s => s.Machinery)
            .WithMany(m => m.LogSessions)
            .HasForeignKey(s => s.MachineryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.Site)
            .WithMany()
            .HasForeignKey(s => s.SiteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.DestinationSite)
            .WithMany()
            .HasForeignKey(s => s.DestinationSiteId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.OperatorWorker)
            .WithMany()
            .HasForeignKey(s => s.OperatorWorkerId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(s => s.CreatedByUser)
            .WithMany()
            .HasForeignKey(s => s.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(s => new { s.MachineryId, s.LogDate, s.SessionId })
            .HasDatabaseName("IX_MachineryLogSessions_Machinery_LogDate");

        builder.HasIndex(s => new { s.SiteId, s.LogDate })
            .HasDatabaseName("IX_MachineryLogSessions_Site_LogDate");

        builder.HasIndex(s => new { s.LogStatus, s.EndTime })
            .HasDatabaseName("IX_MachineryLogSessions_Status_EndTime");
    }
}
