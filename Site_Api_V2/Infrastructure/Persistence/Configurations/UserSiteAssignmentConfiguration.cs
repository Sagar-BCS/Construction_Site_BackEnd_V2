using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class UserSiteAssignmentConfiguration : IEntityTypeConfiguration<UserSiteAssignment>
{
    public void Configure(EntityTypeBuilder<UserSiteAssignment> builder)
    {
        builder.ToTable("UserSiteAssignments", "dbo");

        builder.HasKey(a => new { a.UserId, a.SiteId });
        builder.Property(a => a.UserId).HasMaxLength(50).IsRequired();
        builder.Property(a => a.AssignedOn).HasDefaultValueSql("SYSUTCDATETIME()").IsRequired();

        builder.HasOne(a => a.User)
            .WithMany(u => u.SiteAssignments)
            .HasForeignKey(a => a.UserId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasOne(a => a.Site)
            .WithMany(s => s.UserAssignments)
            .HasForeignKey(a => a.SiteId)
            .OnDelete(DeleteBehavior.Cascade);

        builder.HasIndex(a => a.SiteId).HasDatabaseName("IX_UserSiteAssignments_SiteId");
    }
}
