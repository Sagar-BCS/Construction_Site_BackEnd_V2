using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence.Configurations;

internal sealed class AppLogConfiguration : IEntityTypeConfiguration<AppLog>
{
    public void Configure(EntityTypeBuilder<AppLog> builder)
    {
        builder.ToTable("Logs", "dbo");

        builder.HasKey(l => l.Id);
        builder.Property(l => l.Id).ValueGeneratedOnAdd();

        builder.Property(l => l.Level).HasMaxLength(128);
        builder.Property(l => l.TimeStamp).HasColumnType("datetime").IsRequired();

        builder.HasIndex(l => l.TimeStamp).IsDescending().HasDatabaseName("IX_Logs_TimeStamp");
    }
}
