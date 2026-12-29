using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class AttendanceRecordConfiguration : IEntityTypeConfiguration<AttendanceRecord>
{
    public void Configure(EntityTypeBuilder<AttendanceRecord> builder)
    {
        builder.ToTable("AttendanceRecords", "dbo");

        builder.HasKey(a => a.AttendanceId);
        builder.Property(a => a.AttendanceId).ValueGeneratedOnAdd();

        builder.Property(a => a.UserId).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AttendanceDate).HasColumnType("date").IsRequired();
        builder.Property(a => a.EntryTime).IsRequired();
        builder.Property(a => a.Status).HasMaxLength(30).HasDefaultValue("Checked In").IsRequired();
        builder.Property(a => a.Notes).HasMaxLength(300);
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(a => a.User)
            .WithMany()
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Site)
            .WithMany(s => s.AttendanceRecords)
            .HasForeignKey(a => a.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => new { a.UserId, a.AttendanceDate })
            .IsUnique()
            .HasDatabaseName("UQ_AttendanceRecords_UserId_AttendanceDate");

        builder.HasIndex(a => new { a.SiteId, a.AttendanceDate })
            .HasDatabaseName("IX_AttendanceRecords_SiteId_AttendanceDate");

        builder.HasIndex(a => new { a.UserId, a.AttendanceDate })
            .HasDatabaseName("IX_AttendanceRecords_UserId_AttendanceDate");
    }
}
