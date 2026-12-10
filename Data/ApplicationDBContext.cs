
using FixTrack.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FixTrack.Data
{
    public class ApplicationDbContext
        : IdentityDbContext<ApplicationUser>
    {
        public ApplicationDbContext(
            DbContextOptions<ApplicationDbContext> options)
            : base(options)
        {
        }

        // Database tables.
        public DbSet<Report> Reports => Set<Report>();

        public DbSet<Category> Categories => Set<Category>();

        public DbSet<PurokZone> PurokZones => Set<PurokZone>();

        public DbSet<ReportStatusLog> ReportStatusLogs
            => Set<ReportStatusLog>();

        public DbSet<ReportPhoto> ReportPhotos
            => Set<ReportPhoto>();

        protected override void OnModelCreating(
            ModelBuilder builder)
        {
            base.OnModelCreating(builder);

            // Each tracking number must be unique.
            builder.Entity<Report>()
                .HasIndex(r => r.TrackingNumber)
                .IsUnique();

            // Resident who submitted the report.
            builder.Entity<Report>()
                .HasOne(r => r.Resident)
                .WithMany(u => u.SubmittedReports)
                .HasForeignKey(r => r.ResidentId)
                .OnDelete(DeleteBehavior.Restrict);

            // Report category.
            builder.Entity<Report>()
                .HasOne(r => r.Category)
                .WithMany(c => c.Reports)
                .HasForeignKey(r => r.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            // Report location.
            builder.Entity<Report>()
                .HasOne(r => r.PurokZone)
                .WithMany(p => p.Reports)
                .HasForeignKey(r => r.PurokZoneId)
                .OnDelete(DeleteBehavior.Restrict);

            // Maintenance assignment.
            // NoAction prevents SQL Server cascade path conflicts.
            builder.Entity<Report>()
                .HasOne(r => r.AssignedToUser)
                .WithMany(u => u.AssignedReports)
                .HasForeignKey(r => r.AssignedToUserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Official who overrides the priority.
            builder.Entity<Report>()
                .HasOne(r => r.OverrideByUser)
                .WithMany()
                .HasForeignKey(r => r.OverrideByUserId)
                .OnDelete(DeleteBehavior.NoAction);

            // Self-referencing duplicate relationship.
            builder.Entity<Report>()
                .HasOne(r => r.DuplicateOfReport)
                .WithMany(r => r.DuplicateReports)
                .HasForeignKey(r => r.DuplicateOfReportId)
                .OnDelete(DeleteBehavior.Restrict);

            // Status history belongs to a report.
            builder.Entity<ReportStatusLog>()
                .HasOne(log => log.Report)
                .WithMany(r => r.StatusLogs)
                .HasForeignKey(log => log.ReportId)
                .OnDelete(DeleteBehavior.Cascade);

            // User who performed the action.
            builder.Entity<ReportStatusLog>()
                .HasOne(log => log.ChangedByUser)
                .WithMany(u => u.StatusLogs)
                .HasForeignKey(log => log.ChangedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            // Photos belong to a report.
            builder.Entity<ReportPhoto>()
                .HasOne(photo => photo.Report)
                .WithMany(r => r.Photos)
                .HasForeignKey(photo => photo.ReportId)
                .OnDelete(DeleteBehavior.Cascade);

            // Optional user location.
            builder.Entity<ApplicationUser>()
                .HasOne(u => u.PurokZone)
                .WithMany(p => p.Users)
                .HasForeignKey(u => u.PurokZoneId)
                .OnDelete(DeleteBehavior.SetNull);

            // Store enums as readable strings in SQL Server.
            builder.Entity<Report>()
                .Property(r => r.Status)
                .HasConversion<string>()
                .HasMaxLength(30);

            builder.Entity<Report>()
                .Property(r => r.HazardLevel)
                .HasConversion<string>()
                .HasMaxLength(40);

            builder.Entity<Report>()
                .Property(r => r.CalculatedPriority)
                .HasConversion<string>()
                .HasMaxLength(20);

            builder.Entity<Report>()
                .Property(r => r.OverridePriority)
                .HasConversion<string>()
                .HasMaxLength(20);
        }
    }
}
//yeyeyyy