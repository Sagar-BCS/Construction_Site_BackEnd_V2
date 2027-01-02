using Microsoft.EntityFrameworkCore;
using Site_Api_V2.Domain.Entities;

namespace Site_Api_V2.Infrastructure.Persistence;

/// <summary>Primary Entity Framework Core DbContext targeting SQL Server 2012 (CompatibilityLevel 110).</summary>
public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<UserDetail> UserDetails => Set<UserDetail>();
    public DbSet<MenuItem> MenuItems => Set<MenuItem>();
    public DbSet<AppLog> Logs => Set<AppLog>();
    public DbSet<ConstructionSite> ConstructionSites => Set<ConstructionSite>();
    public DbSet<UserSiteAssignment> UserSiteAssignments => Set<UserSiteAssignment>();
    public DbSet<WorkerSiteAssignment> WorkerSiteAssignments => Set<WorkerSiteAssignment>();
    public DbSet<WorkSchedule> WorkSchedules => Set<WorkSchedule>();
    public DbSet<WorkSchedulePreset> WorkSchedulePresets => Set<WorkSchedulePreset>();
    public DbSet<AttendanceRecord> AttendanceRecords => Set<AttendanceRecord>();
    public DbSet<Contractor> Contractors => Set<Contractor>();
    public DbSet<WorkerSubcategory> WorkerSubcategories => Set<WorkerSubcategory>();
    public DbSet<Worker> Workers => Set<Worker>();
    public DbSet<WorkerDocument> WorkerDocuments => Set<WorkerDocument>();
    public DbSet<MachineryType> MachineryTypes => Set<MachineryType>();
    public DbSet<Machinery> Machinery => Set<Machinery>();
    public DbSet<MachineryLogSession> MachineryLogSessions => Set<MachineryLogSession>();
    public DbSet<MachinerySettlementAdjustment> MachinerySettlementAdjustments => Set<MachinerySettlementAdjustment>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
