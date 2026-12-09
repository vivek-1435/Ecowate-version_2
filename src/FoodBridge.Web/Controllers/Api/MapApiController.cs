using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers.Api;

[Authorize]
[Route("api/map")]
[ApiController]
public class MapApiController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    GeospatialService geospatial) : ControllerBase
{
    [Authorize(Roles = $"{nameof(UserRole.Recipient)},{nameof(UserRole.Admin)}")]
    [HttpGet("listings")]
    public async Task<IActionResult> GetNearbyListings(double? lat, double? lng, double radiusKm = 25, string? category = null, string? q = null)
    {
        var results = await geospatial.FindAvailableListingsAsync(lat, lng, radiusKm, category, q);
        var payload = results.Select(r => new
        {
            id = r.Listing.Id,
            title = r.Listing.Title,
            category = r.Listing.FoodCategory,
            quantity = $"{r.Listing.QuantityAmount:0.##} {r.Listing.QuantityUnit}",
            pickupAddress = r.Listing.PickupAddress,
            latitude = r.Listing.Latitude,
            longitude = r.Listing.Longitude,
            distanceKm = r.DistanceKm,
            donorName = r.Listing.Donor?.OrganizationName ?? r.Listing.Donor?.FullName ?? "Donor",
            donorVerified = r.Listing.Donor?.IsVerified ?? false,
            pickupDeadlineUtc = r.Listing.PickupDeadline,
            detailsUrl = Url.Action("Details", "Recipient", new { id = r.Listing.Id })
        });

        return Ok(payload);
    }

    [HttpGet("task/{taskId:int}/status")]
    public async Task<IActionResult> GetTaskTrackingSnapshot(int taskId)
    {
        var userId = userManager.GetUserId(User);
        var isAdmin = User.IsInRole(nameof(UserRole.Admin));

        var task = await db.VolunteerTasks
            .Include(t => t.Volunteer)
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task?.DonationClaim?.FoodListing is null)
            return NotFound();

        var authorized = isAdmin
            || task.VolunteerId == userId
            || task.DonationClaim.RecipientId == userId
            || task.DonationClaim.FoodListing.DonorId == userId;

        if (!authorized)
            return Forbid();

        return Ok(new
        {
            taskId = task.Id,
            status = task.Status.ToString(),
            gpsConsentGranted = task.GpsConsentGranted,
            volunteerName = task.Volunteer?.FullName,
            volunteerLat = task.GpsConsentGranted ? task.LastLatitude : null,
            volunteerLng = task.GpsConsentGranted ? task.LastLongitude : null,
            pickupLat = task.DonationClaim.FoodListing.Latitude,
            pickupLng = task.DonationClaim.FoodListing.Longitude,
            dropoffLat = task.DonationClaim.DropoffLatitude,
            dropoffLng = task.DonationClaim.DropoffLongitude,
            updatedAt = task.LastLocationUpdatedAt
        });
    }
}
