using Microsoft.EntityFrameworkCore;
using Turna.Backend.Models;

namespace Turna.Backend.Configuration;

/// <summary>
/// Contesto database principale dell'applicazione Turna
/// </summary>
public class ApplicationDbContext : DbContext
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
        : base(options)
    {
    }

    // DbSets - Tabelle del database
    public DbSet<User> Users { get; set; } = null!;
    public DbSet<Company> Companies { get; set; } = null!;
    public DbSet<Site> Sites { get; set; } = null!;
    public DbSet<Shift> Shifts { get; set; } = null!;
    public DbSet<ShiftRequest> ShiftRequests { get; set; } = null!;
    public DbSet<Notification> Notifications { get; set; } = null!;
    public DbSet<Availability> Availabilities { get; set; } = null!;
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;
    public DbSet<EmergencyReport> EmergencyReports { get; set; } = null!;
    public DbSet<SiteStatus> SiteStatuses { get; set; } = null!;
    public DbSet<SiteStatusHistory> SiteStatusHistories { get; set; } = null!;
    public DbSet<TimeEntry> TimeEntries { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configurazione User
        modelBuilder.Entity<User>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => new { e.CompanyId, e.Role });
            entity.HasIndex(e => e.SiteId);

            entity.Property(e => e.Email).HasMaxLength(255).IsRequired();
            entity.Property(e => e.Role).HasConversion<string>();

            // Relazione con Company (nullable)
            entity.HasOne(e => e.Company)
                .WithMany(c => c.Employees)
                .HasForeignKey(e => e.CompanyId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con Site (nullable)
            entity.HasOne(e => e.Site)
                .WithMany(s => s.Employees)
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con Shifts assegnati
            entity.HasMany(e => e.AssignedShifts)
                .WithOne(s => s.Employee)
                .HasForeignKey(s => s.EmployeeId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con Shifts creati
            entity.HasMany(e => e.CreatedShifts)
                .WithOne(s => s.Creator)
                .HasForeignKey(s => s.CreatedBy)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Configurazione Company
        modelBuilder.Entity<Company>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.OwnerId);
            entity.HasIndex(e => new { e.SubscriptionPlan, e.SubscriptionExpiresAt });

            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.SubscriptionPlan).HasConversion<string>();

            // Relazione con Owner
            entity.HasOne(e => e.Owner)
                .WithMany()
                .HasForeignKey(e => e.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            // Relazione con Sites
            entity.HasMany(e => e.Sites)
                .WithOne(s => s.Company)
                .HasForeignKey(s => s.CompanyId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configurazione Site
        modelBuilder.Entity<Site>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.CompanyId);
            entity.HasIndex(e => e.ManagerId);

            // Relazione con Manager
            entity.HasOne(e => e.Manager)
                .WithMany()
                .HasForeignKey(e => e.ManagerId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con Shifts
            entity.HasMany(e => e.Shifts)
                .WithOne(s => s.Site)
                .HasForeignKey(s => s.SiteId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configurazione Shift
        modelBuilder.Entity<Shift>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.SiteId, e.StartTime });
            entity.HasIndex(e => new { e.EmployeeId, e.StartTime });
            entity.HasIndex(e => e.Status);
            entity.HasIndex(e => new { e.StartTime, e.EndTime });

            entity.Property(e => e.Status).HasConversion<string>();

            // Relazioni configurate anche in User
        });

        // Configurazione ShiftRequest
        modelBuilder.Entity<ShiftRequest>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.EmployeeId, e.Status });
            entity.HasIndex(e => new { e.Type, e.Status });
            entity.HasIndex(e => new { e.RequestedDateStart, e.RequestedDateEnd });

            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.Status).HasConversion<string>();

            // Relazione con Employee
            entity.HasOne(e => e.Employee)
                .WithMany(u => u.ShiftRequests)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con Shift (nullable)
            entity.HasOne(e => e.Shift)
                .WithMany(s => s.ShiftRequests)
                .HasForeignKey(e => e.ShiftId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con SwapWithEmployee (nullable)
            entity.HasOne(e => e.SwapWithEmployee)
                .WithMany()
                .HasForeignKey(e => e.SwapWithEmployeeId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con Approver (nullable)
            entity.HasOne(e => e.Approver)
                .WithMany()
                .HasForeignKey(e => e.ApprovedBy)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configurazione Notification
        modelBuilder.Entity<Notification>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.UserId, e.IsRead });
            entity.HasIndex(e => e.SentAt);

            entity.Property(e => e.Type).HasConversion<string>();

            // Relazione con User
            entity.HasOne(e => e.User)
                .WithMany(u => u.Notifications)
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configurazione Availability
        modelBuilder.Entity<Availability>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.EmployeeId, e.DayOfWeek });

            // Relazione con Employee
            entity.HasOne(e => e.Employee)
                .WithMany(u => u.Availabilities)
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Constraint sul giorno della settimana (0-6) - MySQL syntax
            entity.ToTable(t => t.HasCheckConstraint("CK_Availability_DayOfWeek", "`DayOfWeek` >= 0 AND `DayOfWeek` <= 6"));
        });

        // Configurazione AuditLog
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.UserId, e.Action });
            entity.HasIndex(e => new { e.EntityType, e.EntityId });
            entity.HasIndex(e => e.CreatedAt);

            // Relazione con User (nullable)
            entity.HasOne(e => e.User)
                .WithMany()
                .HasForeignKey(e => e.UserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configurazione EmergencyReport
        modelBuilder.Entity<EmergencyReport>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.SiteId, e.Status });
            entity.HasIndex(e => new { e.ReportedByUserId, e.CreatedAt });
            entity.HasIndex(e => new { e.Priority, e.Status });
            entity.HasIndex(e => e.CreatedAt);

            entity.Property(e => e.Type).HasConversion<string>();
            entity.Property(e => e.Status).HasConversion<string>();
            entity.Property(e => e.Priority).HasConversion<string>();

            // Relazione con ReportedByUser
            entity.HasOne(e => e.ReportedByUser)
                .WithMany()
                .HasForeignKey(e => e.ReportedByUserId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con RelatedShift (nullable)
            entity.HasOne(e => e.RelatedShift)
                .WithMany()
                .HasForeignKey(e => e.RelatedShiftId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con ResolvedByUser (nullable)
            entity.HasOne(e => e.ResolvedByUser)
                .WithMany()
                .HasForeignKey(e => e.ResolvedByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        // Configurazione SiteStatus
        modelBuilder.Entity<SiteStatus>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => e.SiteId).IsUnique();
            entity.HasIndex(e => e.LastStatusChange);

            // Relazione con Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con ChangedByUser
            entity.HasOne(e => e.ChangedByUser)
                .WithMany()
                .HasForeignKey(e => e.ChangedByUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configurazione SiteStatusHistory
        modelBuilder.Entity<SiteStatusHistory>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.SiteId, e.Timestamp });
            entity.HasIndex(e => e.Timestamp);

            // Relazione con Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con ChangedByUser
            entity.HasOne(e => e.ChangedByUser)
                .WithMany()
                .HasForeignKey(e => e.ChangedByUserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        // Configurazione TimeEntry
        modelBuilder.Entity<TimeEntry>(entity =>
        {
            entity.HasKey(e => e.Id);

            entity.HasIndex(e => new { e.EmployeeId, e.Timestamp });
            entity.HasIndex(e => new { e.SiteId, e.Timestamp });
            entity.HasIndex(e => new { e.Type, e.Timestamp });
            entity.HasIndex(e => e.ShiftId);

            entity.Property(e => e.Type).HasConversion<string>();

            // Relazione con Employee
            entity.HasOne(e => e.Employee)
                .WithMany()
                .HasForeignKey(e => e.EmployeeId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con Site
            entity.HasOne(e => e.Site)
                .WithMany()
                .HasForeignKey(e => e.SiteId)
                .OnDelete(DeleteBehavior.Cascade);

            // Relazione con Shift (nullable)
            entity.HasOne(e => e.Shift)
                .WithMany()
                .HasForeignKey(e => e.ShiftId)
                .OnDelete(DeleteBehavior.SetNull);

            // Relazione con ManualEntryByUser (nullable)
            entity.HasOne(e => e.ManualEntryByUser)
                .WithMany()
                .HasForeignKey(e => e.ManualEntryByUserId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
