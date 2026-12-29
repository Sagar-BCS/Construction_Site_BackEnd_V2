using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkerConfiguration : IEntityTypeConfiguration<Worker>
{
    public void Configure(EntityTypeBuilder<Worker> builder)
    {
        builder.ToTable("Workers", "dbo");

        builder.HasKey(w => w.WorkerId);
        builder.Property(w => w.WorkerId).ValueGeneratedOnAdd();

        builder.Property(w => w.Name).HasMaxLength(150).IsRequired();
        builder.Property(w => w.DateOfBirth).HasColumnType("date").IsRequired();
        builder.Property(w => w.PhoneNumber).HasMaxLength(30).IsRequired();
        builder.Property(w => w.WorkerCategory).HasConversion<string>().HasMaxLength(30).IsRequired();
        builder.Property(w => w.IdProofType).HasMaxLength(50);
        builder.Property(w => w.IdProofNumber).HasMaxLength(50);
        builder.Property(w => w.BankAccountNumber).HasMaxLength(50);
        builder.Property(w => w.BankIfscCode).HasMaxLength(20);
        builder.Property(w => w.BankName).HasMaxLength(100);
        builder.Property(w => w.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(w => w.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(w => w.Contractor)
            .WithMany(c => c.Workers)
            .HasForeignKey(w => w.ContractorId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(w => w.Subcategory)
            .WithMany(s => s.Workers)
            .HasForeignKey(w => w.SubcategoryId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(w => new { w.IsActive, w.Name }).HasDatabaseName("IX_Workers_IsActive_Name");
        builder.HasIndex(w => w.ContractorId).HasDatabaseName("IX_Workers_ContractorId");
        builder.HasIndex(w => w.SubcategoryId).HasDatabaseName("IX_Workers_SubcategoryId");
    }
}
