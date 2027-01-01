using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;
using Site_Api_V2.Domain.Enums;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class MachineryConfiguration : IEntityTypeConfiguration<Machinery>
{
    public void Configure(EntityTypeBuilder<Machinery> builder)
    {
        builder.ToTable("Machinery", "dbo");

        builder.HasKey(m => m.MachineryId);
        builder.Property(m => m.MachineryId).ValueGeneratedOnAdd();

        builder.Property(m => m.MachineryNumber).HasMaxLength(100).IsRequired();
        builder.Property(m => m.OwnershipType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.UsageType).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(m => m.BillingMode).HasConversion<string>().HasMaxLength(20).HasDefaultValue(BillingMode.Hourly).IsRequired();
        builder.Property(m => m.BaseRate).HasPrecision(18, 2).HasDefaultValue(0m).IsRequired();
        builder.Property(m => m.DeductDiesel).HasDefaultValue(false).IsRequired();
        builder.Property(m => m.Status).HasMaxLength(30).HasDefaultValue("Active").IsRequired();

        builder.Property(m => m.EngineNumber).HasMaxLength(100);
        builder.Property(m => m.ChassisNumber).HasMaxLength(100);
        builder.Property(m => m.RCBookNumber).HasMaxLength(100);
        builder.Property(m => m.RegistrationDate).HasColumnType("date");
        builder.Property(m => m.InsuranceExpiryDate).HasColumnType("date");
        builder.Property(m => m.InsuranceProvider).HasMaxLength(150);
        builder.Property(m => m.PUCExpiryDate).HasColumnType("date");
        builder.Property(m => m.TaxPaidTill).HasColumnType("date");
        builder.Property(m => m.OwnerName).HasMaxLength(150);
        builder.Property(m => m.OwnerPhoneNumber).HasMaxLength(30);
        builder.Property(m => m.PhotoStorageKey).HasMaxLength(500);
        builder.Property(m => m.PhotoContentType).HasMaxLength(100);

        builder.Property(m => m.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(m => m.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(m => m.MachineryType)
            .WithMany(t => t.Machinery)
            .HasForeignKey(m => m.MachineryTypeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(m => m.MachineryNumber)
            .IsUnique()
            .HasDatabaseName("UQ_Machinery_MachineryNumber");

        builder.HasIndex(m => new { m.IsActive, m.MachineryTypeId, m.MachineryNumber })
            .HasDatabaseName("IX_Machinery_IsActive_Type_Number");

        builder.HasIndex(m => m.BillingMode)
            .HasDatabaseName("IX_Machinery_BillingMode");
    }
}
