using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkerDocumentConfiguration : IEntityTypeConfiguration<WorkerDocument>
{
    public void Configure(EntityTypeBuilder<WorkerDocument> builder)
    {
        builder.ToTable("WorkerDocuments", "dbo");

        builder.HasKey(d => d.DocumentId);
        builder.Property(d => d.DocumentId).ValueGeneratedOnAdd();

        builder.Property(d => d.DocumentType).HasMaxLength(50).IsRequired();
        builder.Property(d => d.FileName).HasMaxLength(255).IsRequired();
        builder.Property(d => d.StorageKey).HasMaxLength(500).IsRequired();
        builder.Property(d => d.ContentType).HasMaxLength(100).IsRequired();
        builder.Property(d => d.SizeBytes).IsRequired();
        builder.Property(d => d.UploadedAt).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(d => d.Worker)
            .WithMany(w => w.Documents)
            .HasForeignKey(d => d.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(d => d.WorkerId).HasDatabaseName("IX_WorkerDocuments_WorkerId");
    }
}
