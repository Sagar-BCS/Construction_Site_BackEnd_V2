using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class UserDetailConfiguration : IEntityTypeConfiguration<UserDetail>
{
    public void Configure(EntityTypeBuilder<UserDetail> builder)
    {
        builder.ToTable("UserDetails", "dbo");

        builder.HasKey(u => u.Id);
        builder.Property(u => u.Id).HasMaxLength(50).IsRequired();

        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Gender).HasMaxLength(20);
        builder.Property(u => u.ContactNumber).HasMaxLength(30).IsRequired();
        builder.Property(u => u.EmergencyContact).HasMaxLength(30);
        builder.Property(u => u.Email).HasMaxLength(256).IsRequired();
        builder.Property(u => u.Role).HasMaxLength(30).IsRequired();
        builder.Property(u => u.Address).HasMaxLength(500);
        builder.Property(u => u.AadharNumber).HasMaxLength(20);
        builder.Property(u => u.PanNumber).HasMaxLength(20);
        builder.Property(u => u.BloodGroup).HasMaxLength(10);
        builder.Property(u => u.LicenseNumber).HasMaxLength(50);
        builder.Property(u => u.Remarks).HasMaxLength(500);
        builder.Property(u => u.UserPhotoPath).HasMaxLength(500);
        builder.Property(u => u.UserAdharPhotoPath).HasMaxLength(500);
        builder.Property(u => u.Status).HasMaxLength(20).HasDefaultValue("Active").IsRequired();
        builder.Property(u => u.Password).HasMaxLength(500).IsRequired();
        builder.Property(u => u.CreatedDateTime).HasDefaultValueSql("SYSUTCDATETIME()");
        builder.Property(u => u.CreatedBy).HasMaxLength(50);

        builder.HasIndex(u => u.Email).IsUnique().HasDatabaseName("UQ_UserDetails_Email");
        builder.HasIndex(u => new { u.Role, u.Status }).HasDatabaseName("IX_UserDetails_Role_Status");
    }
}
