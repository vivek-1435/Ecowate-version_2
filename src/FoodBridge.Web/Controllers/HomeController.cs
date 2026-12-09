using System.Diagnostics;
using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.ViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

public class HomeController(ApplicationDbContext db, UserManager<ApplicationUser> userManager) : Controller
{
    public async Task<IActionResult> Index()
    {
        ViewBag.AvailableCount = await db.FoodListings.CountAsync(f => f.Status == ListingStatus.Available && f.PickupDeadline > DateTime.UtcNow);
        ViewBag.CompletedCount = await db.FoodListings.CountAsync(f => f.Status == ListingStatus.Completed);
        ViewBag.VolunteerCount = await db.Users.CountAsync(u => u.Role == UserRole.Volunteer && u.IsActive);
        ViewBag.RecentListings = await db.FoodListings
            .Include(f => f.Donor)
            .Where(f => f.Status == ListingStatus.Available && f.PickupDeadline > DateTime.UtcNow)
            .OrderByDescending(f => f.CreatedAt)
            .Take(6)
            .AsNoTracking()
            .ToListAsync();

        return View();
    }

    [Authorize]
    [HttpGet]
    public IActionResult ReportIssue(int? listingId, string? reportedUserId)
    {
        return View(new SubmitComplaintViewModel
        {
            FoodListingId = listingId,
            ReportedUserId = reportedUserId
        });
    }

    [Authorize]
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReportIssue(SubmitComplaintViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var userId = userManager.GetUserId(User);
        if (string.IsNullOrEmpty(userId))
            return Challenge();

        db.ComplaintReports.Add(new ComplaintReport
        {
            ReporterId = userId,
            FoodListingId = model.FoodListingId,
            ReportedUserId = model.ReportedUserId,
            Category = model.Category,
            Description = model.Description.Trim(),
            Status = ComplaintStatus.Open,
            CreatedAt = DateTime.UtcNow
        });

        await db.SaveChangesAsync();
        TempData["SuccessMessage"] = "Your report has been submitted to the FoodBridge Admin team.";
        return RedirectToAction(nameof(Index));
    }

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }
}
