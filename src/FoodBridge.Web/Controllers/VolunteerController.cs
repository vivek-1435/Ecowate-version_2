using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Controllers;

[Authorize(Roles = nameof(UserRole.Volunteer))]
public class VolunteerController(
    ApplicationDbContext db,
    UserManager<ApplicationUser> userManager,
    DonationWorkflowService workflow) : Controller
{
    public async Task<IActionResult> Tasks()
    {
        var volunteerId = userManager.GetUserId(User)!;

        var rejectedTaskIds = await db.VolunteerTaskRejections
            .Where(r => r.VolunteerId == volunteerId)
            .Select(r => r.VolunteerTaskId)
            .ToListAsync();

        var openTasks = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .ThenInclude(l => l!.Donor)
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.Recipient)
            .Where(t => t.Status == VolunteerTaskStatus.Open
                     && t.VolunteerId == null
                     && !rejectedTaskIds.Contains(t.Id))
            .OrderByDescending(t => t.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        var myTasks = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .ThenInclude(l => l!.Donor)
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.Recipient)
            .Where(t => t.VolunteerId == volunteerId)
            .OrderByDescending(t => t.CreatedAt)
            .AsNoTracking()
            .ToListAsync();

        ViewBag.OpenTasks = openTasks;
        ViewBag.MyTasks = myTasks;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Accept(int id, bool gpsConsentGranted = true)
    {
        var volunteerId = userManager.GetUserId(User)!;
        var result = await workflow.AcceptVolunteerTaskAsync(id, volunteerId, gpsConsentGranted);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return result.Success
            ? RedirectToAction(nameof(ActiveTask), new { id })
            : RedirectToAction(nameof(Tasks));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(int id, string? reason)
    {
        var volunteerId = userManager.GetUserId(User)!;
        var result = await workflow.RejectVolunteerTaskAsync(id, volunteerId, reason);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(Tasks));
    }

    [HttpGet]
    public async Task<IActionResult> ActiveTask(int id)
    {
        var volunteerId = userManager.GetUserId(User)!;
        var task = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .ThenInclude(l => l!.Donor)
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.Recipient)
            .FirstOrDefaultAsync(t => t.Id == id && t.VolunteerId == volunteerId);

        if (task is null)
            return NotFound();

        return View(task);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(int id, VolunteerTaskStatus status)
    {
        var volunteerId = userManager.GetUserId(User)!;
        var result = await workflow.UpdateVolunteerStatusAsync(id, volunteerId, status);
        TempData[result.Success ? "SuccessMessage" : "ErrorMessage"] = result.Message;
        return RedirectToAction(nameof(ActiveTask), new { id });
    }
}
