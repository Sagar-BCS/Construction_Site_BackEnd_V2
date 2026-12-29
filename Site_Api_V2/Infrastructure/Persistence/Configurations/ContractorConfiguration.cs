using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class ContractorConfiguration : IEntityTypeConfiguration<Contractor>
{
    public void Configure(EntityTypeBuilder<Contractor> builder)
    {
        builder.ToTable("Contractors", "dbo");

        builder.HasKey(c => c.ContractorId);
        builder.Property(c => c.ContractorId).ValueGeneratedOnAdd();

        builder.Property(c => c.ContractorName).HasMaxLength(150).IsRequired();
        builder.Property(c => c.Company).HasMaxLength(200);
        builder.Property(c => c.PhoneNumber).HasMaxLength(30);
        builder.Property(c => c.IsActive).HasDefaultValue(true).IsRequired();
        builder.Property(c => c.CreatedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasIndex(c => new { c.IsActive, c.ContractorName }).HasDatabaseName("IX_Contractors_IsActive_Name");
    }
}
