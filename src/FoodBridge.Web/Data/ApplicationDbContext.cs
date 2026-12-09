using FoodBridge.Web.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Data;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<FoodListing> FoodListings => Set<FoodListing>();
    public DbSet<DonationClaim> DonationClaims => Set<DonationClaim>();
    public DbSet<VolunteerTask> VolunteerTasks => Set<VolunteerTask>();
    public DbSet<VolunteerLocationLog> VolunteerLocationLogs => Set<VolunteerLocationLog>();
    public DbSet<VolunteerTaskRejection> VolunteerTaskRejections => Set<VolunteerTaskRejection>();
    public DbSet<ComplaintReport> ComplaintReports => Set<ComplaintReport>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.HasPostgresExtension("postgis");

        builder.Entity<ApplicationUser>(entity =>
        {
            entity.HasIndex(u => u.DefaultLocation).HasMethod("gist");
            entity.HasIndex(u => u.Role);
        });

        builder.Entity<FoodListing>(entity =>
        {
            entity.HasIndex(f => f.PickupLocation).HasMethod("gist");
            entity.HasIndex(f => new { f.Status, f.PickupDeadline });
            entity.Property(f => f.QuantityAmount).HasPrecision(10, 2);

            entity.HasOne(f => f.Donor)
                .WithMany(u => u.FoodListings)
                .HasForeignKey(f => f.DonorId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<DonationClaim>(entity =>
        {
            entity.HasIndex(c => c.FoodListingId).IsUnique();
            entity.HasIndex(c => c.DropoffLocation).HasMethod("gist");

            entity.HasOne(c => c.FoodListing)
                .WithOne(f => f.Claim)
                .HasForeignKey<DonationClaim>(c => c.FoodListingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(c => c.Recipient)
                .WithMany(u => u.Claims)
                .HasForeignKey(c => c.RecipientId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VolunteerTask>(entity =>
        {
            entity.HasIndex(t => t.DonationClaimId).IsUnique();
            entity.HasIndex(t => t.LastKnownLocation).HasMethod("gist");
            entity.HasIndex(t => t.Status);

            entity.HasOne(t => t.DonationClaim)
                .WithOne(c => c.VolunteerTask)
                .HasForeignKey<VolunteerTask>(t => t.DonationClaimId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(t => t.Volunteer)
                .WithMany(u => u.VolunteerTasks)
                .HasForeignKey(t => t.VolunteerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VolunteerLocationLog>(entity =>
        {
            entity.HasIndex(l => new { l.VolunteerTaskId, l.RecordedAt });

            entity.HasOne(l => l.VolunteerTask)
                .WithMany(t => t.LocationLogs)
                .HasForeignKey(l => l.VolunteerTaskId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(l => l.Volunteer)
                .WithMany()
                .HasForeignKey(l => l.VolunteerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<VolunteerTaskRejection>(entity =>
        {
            entity.HasIndex(r => new { r.VolunteerTaskId, r.VolunteerId }).IsUnique();

            entity.HasOne(r => r.VolunteerTask)
                .WithMany(t => t.Rejections)
                .HasForeignKey(r => r.VolunteerTaskId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(r => r.Volunteer)
                .WithMany()
                .HasForeignKey(r => r.VolunteerId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        builder.Entity<ComplaintReport>(entity =>
        {
            entity.HasIndex(c => c.Status);

            entity.HasOne(c => c.Reporter)
                .WithMany()
                .HasForeignKey(c => c.ReporterId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.ReportedUser)
                .WithMany()
                .HasForeignKey(c => c.ReportedUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(c => c.FoodListing)
                .WithMany()
                .HasForeignKey(c => c.FoodListingId)
                .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
