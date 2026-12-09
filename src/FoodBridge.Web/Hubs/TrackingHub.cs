using System.Security.Claims;
using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Hubs;

[Authorize]
public class TrackingHub(ApplicationDbContext db) : Hub
{
    public static string TaskGroup(int taskId) => $"task-{taskId}";

    /// <summary>
    /// Joins a task's live tracking group only if the caller is the assigned volunteer,
    /// the listing donor, the claim recipient, or an administrator.
    /// </summary>
    public async Task<object> JoinTaskTracking(int taskId)
    {
        var userId = Context.UserIdentifier;
        var isAdmin = Context.User?.IsInRole(nameof(UserRole.Admin)) ?? false;

        var task = await db.VolunteerTasks
            .Include(t => t.DonationClaim)
            .ThenInclude(c => c!.FoodListing)
            .FirstOrDefaultAsync(t => t.Id == taskId);

        if (task?.DonationClaim?.FoodListing is null)
            throw new HubException("Tracking task not found.");

        var isAuthorized = isAdmin
            || task.VolunteerId == userId
            || task.DonationClaim.RecipientId == userId
            || task.DonationClaim.FoodListing.DonorId == userId;

        if (!isAuthorized)
            throw new HubException("Not authorized to view tracking for this donation.");

        await Groups.AddToGroupAsync(Context.ConnectionId, TaskGroup(taskId));

        return new
        {
            taskId = task.Id,
            status = task.Status.ToString(),
            gpsConsentGranted = task.GpsConsentGranted,
            latitude = task.GpsConsentGranted ? task.LastLatitude : null,
            longitude = task.GpsConsentGranted ? task.LastLongitude : null,
            updatedAt = task.LastLocationUpdatedAt
        };
    }

    public async Task LeaveTaskTracking(int taskId)
    {
        await Groups.RemoveFromGroupAsync(Context.ConnectionId, TaskGroup(taskId));
    }

    /// <summary>
    /// Broadcasts the volunteer's live GPS coordinates to authorized viewers during an active task.
    /// Requires explicit volunteer GPS consent.
    /// </summary>
    [Authorize(Roles = nameof(UserRole.Volunteer))]
    public async Task SendVolunteerLocation(int taskId, double latitude, double longitude, double? accuracyMeters)
    {
        var volunteerId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(volunteerId))
            throw new HubException("User identity missing.");

        var task = await db.VolunteerTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.VolunteerId == volunteerId);

        if (task is null)
            throw new HubException("Assigned volunteer task not found.");

        if (task.Status is not (VolunteerTaskStatus.Accepted or VolunteerTaskStatus.PickedUp or VolunteerTaskStatus.InTransit))
            throw new HubException("GPS tracking is only active during an in-progress pickup/delivery task.");

        if (!task.GpsConsentGranted)
            throw new HubException("Volunteer GPS sharing consent is currently disabled.");

        var point = GeospatialService.CreatePoint(latitude, longitude);
        var now = DateTime.UtcNow;

        task.LastKnownLocation = point;
        task.LastLocationUpdatedAt = now;

        db.VolunteerLocationLogs.Add(new VolunteerLocationLog
        {
            VolunteerTaskId = task.Id,
            VolunteerId = volunteerId,
            Location = point,
            AccuracyMeters = accuracyMeters,
            RecordedAt = now
        });

        await db.SaveChangesAsync();

        await Clients.Group(TaskGroup(taskId)).SendAsync("ReceiveVolunteerLocation", new
        {
            taskId = task.Id,
            latitude,
            longitude,
            accuracyMeters,
            status = task.Status.ToString(),
            updatedAt = now
        });
    }

    [Authorize(Roles = nameof(UserRole.Volunteer))]
    public async Task SetGpsConsent(int taskId, bool granted)
    {
        var volunteerId = Context.UserIdentifier;
        var task = await db.VolunteerTasks
            .FirstOrDefaultAsync(t => t.Id == taskId && t.VolunteerId == volunteerId);

        if (task is null)
            throw new HubException("Assigned volunteer task not found.");

        task.GpsConsentGranted = granted;
        await db.SaveChangesAsync();

        await Clients.Group(TaskGroup(taskId)).SendAsync("GpsConsentChanged", new
        {
            taskId = task.Id,
            gpsConsentGranted = granted,
            updatedAt = DateTime.UtcNow
        });
    }
}
