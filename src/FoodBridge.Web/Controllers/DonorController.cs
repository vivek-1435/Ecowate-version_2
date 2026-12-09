using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using FoodBridge.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

[Authorize(Roles = nameof(UserRole.Donor))]
public class DonorController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    DonationWorkflowService workflow) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var userId = userManager.GetUserId(User);
        var listings = await db.FoodListings
            .Include(l => l.Claim)
            .ThenInclude(c => c!.Recipient)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.VolunteerTask)
            .ThenInclude(t => t!.Volunteer)
            .Where(l => l.DonorId == userId)
            .OrderByDescending(l => l.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return View(listings);
    }

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var user = await userManager.GetUserAsync(User);
        return View(new CreateFoodListingViewModel
        {
            PickupAddress = user?.Address ?? string.Empty,
            Latitude = user?.Latitude ?? 37.7749,
            Longitude = user?.Longitude ?? -122.4194,
            PickupDeadline = DateTime.UtcNow.AddHours(6),
            ExpiryTime = DateTime.UtcNow.AddHours(12)
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(CreateFoodListingViewModel model)
    {
        if (model.PickupDeadline <= DateTime.UtcNow)
            ModelState.AddModelError(nameof(model.PickupDeadline), "Pickup deadline must be in the future.");

        if (model.ExpiryTime < model.PickupDeadline)
            ModelState.AddModelError(nameof(model.ExpiryTime), "Expiry time cannot be earlier than the pickup deadline.");

        if (!ModelState.IsValid)
            return View(model);

        var donorId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(donorId))
            return Challenge();

        var listing = new FoodListing
        {
            DonorId = donorId,
            Title = model.Title.Trim(),
            FoodCategory = model.FoodCategory,
            QuantityAmount = model.QuantityAmount,
            QuantityUnit = model.QuantityUnit.Trim(),
            Description = model.Description.Trim(),
            DietaryNotes = string.IsNullOrWhiteSpace(model.DietaryNotes) ? null : model.DietaryNotes.Trim(),
            ExpiryTime = DateTime.SpecifyKind(model.ExpiryTime, DateTimeKind.Utc),
            PickupDeadline = DateTime.SpecifyKind(model.PickupDeadline, DateTimeKind.Utc),
            PickupAddress = model.PickupAddress.Trim(),
            PickupLocation = GeospatialService.CreatePoint(model.Latitude, model.Longitude),
            Status = ListingStatus.Available,
            CreatedAt = DateTime.UtcNow,
            UpdatedAt = DateTime.UtcNow
        };

        db.FoodListings.Add(listing);
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Surplus food listing published!";
        return RedirectToAction(nameof(Details), new { id = listing.Id });
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id)
    {
        var donorId = userManager.GetUserId(User);
        var listing = await db.FoodListings
            .Include(l => l.Donor)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.Recipient)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.VolunteerTask)
            .ThenInclude(t => t!.Volunteer)
            .FirstOrDefaultAsync(l => l.Id == id && l.DonorId == donorId);

        if (listing is null)
            return NotFound();

        return View(listing);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ConfirmPickup(int id)
    {
        var donorId = userManager.GetUserId(User)!;
        var result = await workflow.ConfirmPickupByDonorAsync(id, donorId);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Cancel(int id)
    {
        var donorId = userManager.GetUserId(User);
        var listing = await db.FoodListings.FirstOrDefaultAsync(l => l.Id == id && l.DonorId == donorId);
        if (listing is null)
            return NotFound();

        if (listing.Status != ListingStatus.Available)
        {
            TempData["ErrorMessage"] = "Only unclaimed listings can be cancelled directly.";
            return RedirectToAction(nameof(Details), new { id });
        }

        listing.Status = ListingStatus.Cancelled;
        listing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = "Listing cancelled.";
        return RedirectToAction(nameof(Dashboard));
    }
}
