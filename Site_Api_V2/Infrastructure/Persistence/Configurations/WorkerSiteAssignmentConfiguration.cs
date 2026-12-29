using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class WorkerSiteAssignmentConfiguration : IEntityTypeConfiguration<WorkerSiteAssignment>
{
    public void Configure(EntityTypeBuilder<WorkerSiteAssignment> builder)
    {
        builder.ToTable("WorkerSiteAssignments", "dbo");

        builder.HasKey(a => new { a.WorkerId, a.SiteId });
        builder.Property(a => a.AssignedOn).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(a => a.Worker)
            .WithMany(w => w.SiteAssignments)
            .HasForeignKey(a => a.WorkerId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Site)
            .WithMany(s => s.WorkerAssignments)
            .HasForeignKey(a => a.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => a.SiteId).HasDatabaseName("IX_WorkerSiteAssignments_SiteId");
    }
}
