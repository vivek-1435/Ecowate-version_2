using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Services;

public record WorkflowActionResult(bool Success, string Message);

public class DonationWorkflowService(ApplicationDbContext db)
{
    public async Task<WorkflowActionResult> ClaimListingAsync(
        int listingId,
        string recipientId,
        bool needsVolunteer,
        string dropoffAddress,
        double dropoffLat,
        double dropoffLng,
        string? notes)
    {
        await using var tx = await db.Database.BeginTransactionAsync();

        var listing = await db.FoodListings
            .Include(l => l.Claim)
            .FirstOrDefaultAsync(l => l.Id == listingId);

        if (listing is null)
            return new WorkflowActionResult(false, "Food listing not found.");

        if (listing.Status != ListingStatus.Available || listing.Claim is not null)
            return new WorkflowActionResult(false, "This food listing has already been claimed.");

        if (listing.DonorId == recipientId)
            return new WorkflowActionResult(false, "Donors cannot claim their own listing.");

        if (listing.PickupDeadline <= DateTime.UtcNow)
        {
            listing.Status = ListingStatus.Expired;
            listing.UpdatedAt = DateTime.UtcNow;
            await db.SaveChangesAsync();
            await tx.CommitAsync();
            return new WorkflowActionResult(false, "Pickup deadline for this listing has passed.");
        }

        var claim = new DonationClaim
        {
            FoodListingId = listing.Id,
            RecipientId = recipientId,
            NeedsVolunteer = needsVolunteer,
            DropoffAddress = dropoffAddress.Trim(),
            DropoffLocation = GeospatialService.CreatePoint(dropoffLat, dropoffLng),
            Notes = string.IsNullOrWhiteSpace(notes) ? null : notes.Trim(),
            Status = needsVolunteer ? ClaimStatus.VolunteerRequested : ClaimStatus.PendingPickup,
            CreatedAt = DateTime.UtcNow
        };

        db.DonationClaims.Add(claim);
        listing.Status = ListingStatus.Claimed;
        listing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        if (needsVolunteer)
        {
            var task = new VolunteerTask
            {
                DonationClaimId = claim.Id,
                Status = VolunteerTaskStatus.Open,
                CreatedAt = DateTime.UtcNow
            };
            db.VolunteerTasks.Add(task);
            await db.SaveChangesAsync();
        }

        await tx.CommitAsync();
        return new WorkflowActionResult(true, needsVolunteer
            ? "Donation claimed! A volunteer pickup task has been published."
            : "Donation claimed for self-pickup! Coordinate directly with the donor.");
    }

    public async Task<WorkflowActionResult> AcceptVolunteerTaskAsync(int taskId, string volunteerId, bool gpsConsentGranted)
    {
        var task = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task is null)
            return new WorkflowActionResult(false, "Volunteer task not found.");

        if (task.Status != VolunteerTaskStatus.Open || task.VolunteerId is not null)
            return new WorkflowActionResult(false, "This task has already been accepted by another volunteer.");

        task.VolunteerId = volunteerId;
        task.Status = VolunteerTaskStatus.Accepted;
        task.GpsConsentGranted = gpsConsentGranted;
        task.AcceptedAt = DateTime.UtcNow;

        if (task.DonationClaim is not null)
        {
            task.DonationClaim.Status = ClaimStatus.InProgress;
            if (task.DonationClaim.FoodListing is not null)
            {
                task.DonationClaim.FoodListing.Status = ListingStatus.Assigned;
                task.DonationClaim.FoodListing.UpdatedAt = DateTime.UtcNow;
            }
        }

        await db.SaveChangesAsync();
        return new WorkflowActionResult(true, "Pickup & delivery task accepted.");
    }

    public async Task<WorkflowActionResult> RejectVolunteerTaskAsync(int taskId, string volunteerId, string? reason)
    {
        var task = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task is null)
            return new WorkflowActionResult(false, "Volunteer task not found.");

        if (task.Status is VolunteerTaskStatus.PickedUp or VolunteerTaskStatus.InTransit or VolunteerTaskStatus.Completed)
            return new WorkflowActionResult(false, "Cannot reject a task after food has already been picked up.");

        var existingRejection = await db.VolunteerTaskRejections
            .FirstOrDefaultAsync(r => r.VolunteerTaskId == taskId && r.VolunteerId == volunteerId);

        if (existingRejection is null)
        {
            db.VolunteerTaskRejections.Add(new VolunteerTaskRejection
            {
                VolunteerTaskId = taskId,
                VolunteerId = volunteerId,
                Reason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim(),
                RejectedAt = DateTime.UtcNow
            });
        }

        if (task.VolunteerId == volunteerId)
        {
            task.VolunteerId = null;
            task.Status = VolunteerTaskStatus.Open;
            task.GpsConsentGranted = false;
            task.AcceptedAt = null;
            if (task.DonationClaim is not null)
            {
                task.DonationClaim.Status = ClaimStatus.VolunteerRequested;
                if (task.DonationClaim.FoodListing is not null)
                {
                    task.DonationClaim.FoodListing.Status = ListingStatus.Claimed;
                    task.DonationClaim.FoodListing.UpdatedAt = DateTime.UtcNow;
                }
            }
        }

        await db.SaveChangesAsync();
        return new WorkflowActionResult(true, "Task declined and returned to the volunteer pool.");
    }

    public async Task<WorkflowActionResult> ConfirmPickupByDonorAsync(int listingId, string donorId)
    {
        var listing = await db.FoodListings
            .Include(l => l.Claim)
            .ThenInclude(c => c!.VolunteerTask)
            .FirstOrDefaultAsync(l => l.Id == listingId && l.DonorId == donorId);

        if (listing?.Claim is null)
            return new WorkflowActionResult(false, "Claimed donation not found.");

        listing.Claim.DonorConfirmedPickup = true;
        listing.Claim.DonorConfirmedPickupAt = DateTime.UtcNow;

        if (listing.Status is ListingStatus.Claimed or ListingStatus.Assigned)
        {
            listing.Status = listing.Claim.NeedsVolunteer ? ListingStatus.PickedUp : ListingStatus.PickedUp;
            listing.UpdatedAt = DateTime.UtcNow;
        }

        if (!listing.Claim.NeedsVolunteer)
        {
            listing.Claim.Status = ClaimStatus.InProgress;
        }

        await db.SaveChangesAsync();
        return new WorkflowActionResult(true, "Food pickup confirmed by donor.");
    }

    public async Task<WorkflowActionResult> UpdateVolunteerStatusAsync(int taskId, string volunteerId, VolunteerTaskStatus newStatus)
    {
        var task = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .FirstOrDefaultAsync(t => t.Id == taskId && t.VolunteerId == volunteerId);

        if (task?.DonationClaim?.FoodListing is null)
            return new WorkflowActionResult(false, "Active volunteer task not found.");

        var listing = task.DonationClaim.FoodListing;
        var claim = task.DonationClaim;

        switch (newStatus)
        {
            case VolunteerTaskStatus.PickedUp:
                task.Status = VolunteerTaskStatus.PickedUp;
                task.VolunteerConfirmedPickup = true;
                task.PickedUpAt ??= DateTime.UtcNow;
                claim.Status = ClaimStatus.InProgress;
                listing.Status = ListingStatus.PickedUp;
                break;

            case VolunteerTaskStatus.InTransit:
                task.Status = VolunteerTaskStatus.InTransit;
                task.VolunteerConfirmedPickup = true;
                task.PickedUpAt ??= DateTime.UtcNow;
                claim.Status = ClaimStatus.InProgress;
                listing.Status = ListingStatus.InTransit;
                break;

            case VolunteerTaskStatus.Completed:
                task.Status = VolunteerTaskStatus.Completed;
                task.VolunteerConfirmedDelivery = true;
                task.CompletedAt = DateTime.UtcNow;
                task.GpsConsentGranted = false;
                claim.Status = claim.RecipientConfirmedDelivery ? ClaimStatus.Completed : ClaimStatus.Delivered;
                if (claim.RecipientConfirmedDelivery)
                    listing.Status = ListingStatus.Completed;
                break;

            default:
                return new WorkflowActionResult(false, "Invalid volunteer status transition.");
        }

        listing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();
        return new WorkflowActionResult(true, $"Task status updated to {newStatus}.");
    }

    public async Task<WorkflowActionResult> ConfirmDeliveryByRecipientAsync(int claimId, string recipientId)
    {
        var claim = await db.DonationClaims
            .Include(c => c.FoodListing)
            .Include(c => c.VolunteerTask)
            .FirstOrDefaultAsync(c => c.Id == claimId && c.RecipientId == recipientId);

        if (claim?.FoodListing is null)
            return new WorkflowActionResult(false, "Donation claim not found.");

        claim.RecipientConfirmedDelivery = true;
        claim.RecipientConfirmedDeliveryAt = DateTime.UtcNow;
        claim.Status = ClaimStatus.Completed;
        claim.FoodListing.Status = ListingStatus.Completed;
        claim.FoodListing.UpdatedAt = DateTime.UtcNow;

        if (claim.VolunteerTask is not null && claim.VolunteerTask.Status != VolunteerTaskStatus.Completed)
        {
            claim.VolunteerTask.Status = VolunteerTaskStatus.Completed;
            claim.VolunteerTask.CompletedAt = DateTime.UtcNow;
            claim.VolunteerTask.GpsConsentGranted = false;
        }

        await db.SaveChangesAsync();
        return new WorkflowActionResult(true, "Delivery confirmed! Donation marked as completed.");
    }
}
