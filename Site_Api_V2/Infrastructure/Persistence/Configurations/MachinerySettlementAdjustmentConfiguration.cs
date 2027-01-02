using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class MachinerySettlementAdjustmentConfiguration : IEntityTypeConfiguration<MachinerySettlementAdjustment>
{
    public void Configure(EntityTypeBuilder<MachinerySettlementAdjustment> builder)
    {
        builder.ToTable("MachinerySettlementAdjustments", "dbo");

        builder.HasKey(a => a.AdjustmentId);
        builder.Property(a => a.AdjustmentId).ValueGeneratedOnAdd();

        builder.Property(a => a.BillingYear).IsRequired();
        builder.Property(a => a.BillingMonth).IsRequired();
        builder.Property(a => a.Title).HasMaxLength(150).IsRequired();
        builder.Property(a => a.AmountDelta).HasPrecision(18, 2).IsRequired();
        builder.Property(a => a.Notes).HasMaxLength(300);
        builder.Property(a => a.CreatedByUserId).HasMaxLength(50).IsRequired();
        builder.Property(a => a.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(a => a.Machinery)
            .WithMany(m => m.SettlementAdjustments)
            .HasForeignKey(a => a.MachineryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(a => a.CreatedByUser)
            .WithMany()
            .HasForeignKey(a => a.CreatedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => new { a.MachineryId, a.BillingYear, a.BillingMonth, a.AdjustmentId })
            .HasDatabaseName("IX_MachinerySettlementAdjustments_Machinery_Period");
    }
}
