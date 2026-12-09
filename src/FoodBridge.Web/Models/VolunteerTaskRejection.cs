using System.ComponentModel.DataAnnotations;

namespace FoodBridge.Web.Models;

public class VolunteerTaskRejection
{
    public int Id { get; set; }

    public int VolunteerTaskId { get; set; }
    public VolunteerTask? VolunteerTask { get; set; }

    [Required]
    public string VolunteerId { get; set; } = string.Empty;
    public ApplicationUser? Volunteer { get; set; }

    [MaxLength(400)]
    public string? Reason { get; set; }

    public DateTime RejectedAt { get; set; } = DateTime.UtcNow;
}
