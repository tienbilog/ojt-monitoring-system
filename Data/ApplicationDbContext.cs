using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using OjtMonitoringSystem.Constants;
using OjtMonitoringSystem.Models;

namespace OjtMonitoringSystem.Data;

public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    public DbSet<Company> Companies => Set<Company>();
    public DbSet<Placement> Placements => Set<Placement>();
    public DbSet<TimeLog> TimeLogs => Set<TimeLog>();
    public DbSet<WeeklyReport> WeeklyReports => Set<WeeklyReport>();
    public DbSet<Evaluation> Evaluations => Set<Evaluation>();

    protected override void OnModelCreating(ModelBuilder b)
    {
        base.OnModelCreating(b);

        // DB-level CHECK constraints are applied on SQL Server only (the app validates everywhere).
        var useChecks = Database.IsSqlServer();

        // ---- ApplicationUser: unique email + unique student number ----
        b.Entity<ApplicationUser>(e =>
        {
            e.HasIndex(u => u.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
            e.HasIndex(u => u.StudentNumber).IsUnique().HasFilter("[StudentNumber] IS NOT NULL");
        });

        // ---- Company ----
        b.Entity<Company>(e =>
        {
            e.HasIndex(c => c.Name).IsUnique();
            e.Property(c => c.MoaStatus).HasDefaultValue(MoaStatus.Pending);
        });

        // ---- Placement (two FKs to the same user table, no cascade) ----
        b.Entity<Placement>(e =>
        {
            e.HasOne(p => p.Student).WithMany(u => u.StudentPlacements)
                .HasForeignKey(p => p.StudentId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Supervisor).WithMany(u => u.SupervisorPlacements)
                .HasForeignKey(p => p.SupervisorId).OnDelete(DeleteBehavior.Restrict);
            e.HasOne(p => p.Company).WithMany(c => c.Placements)
                .HasForeignKey(p => p.CompanyId).OnDelete(DeleteBehavior.Restrict);

            // Only one Active placement per student (E-008)
            e.HasIndex(p => p.StudentId).IsUnique()
                .HasFilter($"[Status] = '{PlacementStatus.Active}'")
                .HasDatabaseName("UX_Placement_OneActivePerStudent");

            e.Property(p => p.Status).HasDefaultValue(PlacementStatus.Active);
            e.Property(p => p.RequiredHours).HasDefaultValue(AppLimits.DefaultRequiredHours);

            if (useChecks) e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Placement_Dates", "[EndDate] > [StartDate]");
                t.HasCheckConstraint("CK_Placement_RequiredHours", "[RequiredHours] > 0");
            });
        });

                // ---- TimeLog ----
        b.Entity<TimeLog>(e =>
        {
            e.HasOne(l => l.Placement).WithMany(p => p.TimeLogs)
                .HasForeignKey(l => l.PlacementId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(l => new { l.PlacementId, l.LogDate }).IsUnique();   // E-005: one log per day

            e.Property(l => l.Status).HasDefaultValue(LogStatus.Open);
            e.Property(l => l.BreakMinutes).HasDefaultValue(AppLimits.DefaultBreakMinutes);

            if (useChecks) e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_TimeLog_TimeOrder", "[TimeOut] IS NULL OR [TimeOut] > [TimeIn]");
                t.HasCheckConstraint("CK_TimeLog_Break", "[BreakMinutes] >= 0");
                t.HasCheckConstraint("CK_TimeLog_Hours", "[Hours] IS NULL OR ([Hours] >= 0 AND [Hours] <= 24)");
            });
        });

        // ---- WeeklyReport ----
        b.Entity<WeeklyReport>(e =>
        {
            e.HasOne(r => r.Placement).WithMany(p => p.WeeklyReports)
                .HasForeignKey(r => r.PlacementId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(r => new { r.PlacementId, r.WeekStartDate }).IsUnique();
        });

        // ---- Evaluation (one per placement) ----
        b.Entity<Evaluation>(e =>
        {
            e.HasOne(v => v.Placement).WithOne(p => p.Evaluation)
                .HasForeignKey<Evaluation>(v => v.PlacementId).OnDelete(DeleteBehavior.Restrict);

            e.HasIndex(v => v.PlacementId).IsUnique();

            if (useChecks) e.ToTable(t =>
            {
                t.HasCheckConstraint("CK_Evaluation_Ratings",
                    "[Punctuality] BETWEEN 1 AND 5 AND [WorkQuality] BETWEEN 1 AND 5 AND " +
                    "[Initiative] BETWEEN 1 AND 5 AND [Teamwork] BETWEEN 1 AND 5 AND " +
                    "[Professionalism] BETWEEN 1 AND 5");
            });
        });
    }
}
