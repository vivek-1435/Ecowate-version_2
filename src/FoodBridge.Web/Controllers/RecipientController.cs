using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using FoodBridge.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

[Authorize(Roles = $"{nameof(UserRole.Recipient)},{nameof(UserRole.Admin)}")]
public class RecipientController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    GeospatialService geospatial,
    DonationWorkflowService workflow) : Controller
{
    public async Task<IActionResult> Discover(double? lat, double? lng, double radiusKm = 25, string? category = null, string? q = null)
    {
        var user = await userManager.GetUserAsync(User);
        var effectiveLat = lat ?? user?.Latitude ?? 37.7749;
        var effectiveLng = lng ?? user?.Longitude ?? -122.4194;

        var results = await geospatial.FindAvailableListingsAsync(effectiveLat, effectiveLng, radiusKm, category, q);

        return View(new DiscoverListingsViewModel
        {
            SearchLatitude = effectiveLat,
            SearchLongitude = effectiveLng,
            RadiusKm = radiusKm,
            Category = category,
            Query = q,
            Results = results
        });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var user = await userManager.GetUserAsync(User);
        var listing = await db.FoodListings
            .Include(l => l.Donor)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.Recipient)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.VolunteerTask)
            .ThenInclude(t => t!.Volunteer)
            .FirstOrDefaultAsync(l => l.Id == id);

        if (listing is null)
            return NotFound();

        ViewBag.ClaimModel = new ClaimFoodViewModel
        {
            FoodListingId = listing.Id,
            DropoffAddress = user?.Address ?? string.Empty,
            DropoffLatitude = user?.Latitude ?? listing.Latitude,
            DropoffLongitude = user?.Longitude ?? listing.Longitude,
            NeedsVolunteer = true
        };

        return View(listing);
    }

    [Authorize(Roles = nameof(UserRole.Recipient))]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Claim(ClaimFoodViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = "Please provide a valid drop-off address and location.";
            return RedirectToAction(nameof(Details), new { id = model.FoodListingId });
        }

        var recipientId = userManager.GetUserId(User)!;
        var result = await workflow.ClaimListingAsync(
            model.FoodListingId,
            recipientId,
            model.NeedsVolunteer,
            model.DropoffAddress,
            model.DropoffLatitude,
            model.DropoffLongitude,
            model.Notes);

        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return result.Success
            ? RedirectToAction(nameof(MyClaims))
            : RedirectToAction(nameof(Details), new { id = model.FoodListingId });
    }

    [Authorize(Roles = nameof(UserRole.Recipient))]
    [HttpGet]
    public async Task<IActionResult> MyClaims()
    {
        var recipientId = userManager.GetUserId(User);
        var claims = await db.DonationClaims
            .Include(c => c.FoodListing)
            .ThenInclude(l => l!.Donor)
            .Include(c => c.VolunteerTask)
            .ThenInclude(t => t!.Volunteer)
            .Where(c => c.RecipientId == recipientId)
            .OrderByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return View(claims);
    }

    [Authorize(Roles = nameof(UserRole.Recipient))]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmDelivery(int claimId, int listingId)
    {
        var recipientId = userManager.GetUserId(User)!;
        var result = await workflow.ConfirmDeliveryByRecipientAsync(claimId, recipientId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id = listingId });
    }
}
