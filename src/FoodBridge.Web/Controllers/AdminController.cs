using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

[Authorize(Roles = nameof(UserRole.Admin))]
public class AdminController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Dashboard()
    {
        var vm = new AdminDashboardViewModel
        {
            TotalUsers = await db.Users.CountAsync(),
            VerifiedUsers = await db.Users.CountAsync(u => u.IsVerified),
            TotalDonors = await db.Users.CountAsync(u => u.Role == UserRole.Donor),
            TotalRecipients = await db.Users.CountAsync(u => u.Role == UserRole.Recipient),
            TotalVolunteers = await db.Users.CountAsync(u => u.Role == UserRole.Volunteer),
            TotalListings = await db.FoodListings.CountAsync(),
            AvailableListings = await db.FoodListings.CountAsync(l => l.Status == ListingStatus.Available),
            ActiveDeliveries = await db.FoodListings.CountAsync(l =>
                l.Status == ListingStatus.Claimed ||
                l.Status == ListingStatus.Assigned ||
                l.Status == ListingStatus.PickedUp ||
                l.Status == ListingStatus.InTransit),
            CompletedDonations = await db.FoodListings.CountAsync(l => l.Status == ListingStatus.Completed),
            OpenComplaints = await db.ComplaintReports.CountAsync(c => c.Status == ComplaintStatus.Open || c.Status == ComplaintStatus.UnderReview),
            RecentListings = await db.FoodListings
                .Include(l => l.Donor)
                .Include(l => l.Claim)
                .ThenInclude(c => c!.Recipient)
                .OrderByDescending(l => l.CreatedAt)
                .Take(10)
                .AsNoTracking()
                .ToListAsync(),
            ActiveVolunteerTasks = await db.VolunteerTasks
                .Include(t => t.Volunteer)
                .Include(t => t.DonationClaim)
                .ThenInclude(c => c!.FoodListing)
                .Where(t => t.Status == VolunteerTaskStatus.Accepted ||
                            t.Status == VolunteerTaskStatus.PickedUp ||
                            t.Status == VolunteerTaskStatus.InTransit)
                .OrderByDescending(t => t.LastLocationUpdatedAt ?? t.AcceptedAt)
                .AsNoTracking()
                .ToListAsync()
        };

        return View(vm);
    }

    public async Task<IActionResult> Users(UserRole? roleFilter = null)
    {
        var query = db.Users.AsQueryable();
        if (roleFilter.HasValue)
            query = query.Where(u => u.Role == roleFilter.Value);

        var users = await query
            .OrderByDescending(u => u.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.RoleFilter = roleFilter;
        return View(users);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleVerify(string id)
    {
        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return NotFound();

        user.IsVerified = !user.IsVerified;
        await userManager.UpdateAsync(user);
        TempData["SuccessMessage"] = $"{user.FullName} verification set to {(user.IsVerified ? "Verified" : "Unverified")}.";
        return RedirectToAction(nameof(Users));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(string id)
    {
        var currentUserId = userManager.GetUserId(User);
        if (id == currentUserId)
        {
            TempData["ErrorMessage"] = "You cannot suspend your own administrator account.";
            return RedirectToAction(nameof(Users));
        }

        var user = await userManager.FindByIdAsync(id);
        if (user is null)
            return NotFound();

        user.IsActive = !user.IsActive;
        await userManager.UpdateAsync(user);
        TempData["SuccessMessage"] = $"{user.FullName} is now {(user.IsActive ? "Active" : "Suspended")}.";
        return RedirectToAction(nameof(Users));
    }

    public async Task<IActionResult> Listings()
    {
        var listings = await db.FoodListings
            .Include(l => l.Donor)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.Recipient)
            .Include(l => l.Claim)
            .ThenInclude(c => c!.VolunteerTask)
            .ThenInclude(t => t!.Volunteer)
            .OrderByDescending(l => l.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return View(listings);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelListing(int id)
    {
        var listing = await db.FoodListings.FindAsync(id);
        if (listing is null)
            return NotFound();

        listing.Status = ListingStatus.Cancelled;
        listing.UpdatedAt = DateTime.UtcNow;
        await db.SaveChangesAsync();

        TempData["SuccessMessage"] = $"Listing #{id} marked as cancelled.";
        return RedirectToAction(nameof(Listings));
    }

    public async Task<IActionResult> Complaints()
    {
        var complaints = await db.ComplaintReports
            .Include(c => c.Reporter)
            .Include(c => c.ReportedUser)
            .Include(c => c.FoodListing)
            .OrderByDescending(c => c.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        return View(complaints);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateComplaint(int id, ComplaintStatus status, string? adminNotes)
    {
        var complaint = await db.ComplaintReports.FindAsync(id);
        if (complaint is null)
            return NotFound();

        complaint.Status = status;
        complaint.AdminNotes = string.IsNullOrWhiteSpace(adminNotes) ? complaint.AdminNotes : adminNotes.Trim();
        if (status is ComplaintStatus.Resolved or ComplaintStatus.Dismissed)
            complaint.ResolvedAt = DateTime.UtcNow;

        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = $"Complaint #{id} updated to {status}.";
        return RedirectToAction(nameof(Complaints));
    }
}
