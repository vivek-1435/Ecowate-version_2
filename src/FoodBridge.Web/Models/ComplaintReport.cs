using System.ComponentModel.DataAnnotations;

namespace FoodBridge.Web.Models;

public class ComplaintReport
{
    public int Id { get; set; }

    [Required]
    public string ReporterId { get; set; } = string.Empty;
    public ApplicationUser? Reporter { get; set; }

    public int? FoodListingId { get; set; }
    public FoodListing? FoodListing { get; set; }

    public string? ReportedUserId { get; set; }
    public ApplicationUser? ReportedUser { get; set; }

    [Required, MaxLength(80)]
    public string Category { get; set; } = "Food Quality";

    [Required, MaxLength(1200)]
    public string Description { get; set; } = string.Empty;

    public ComplaintStatus Status { get; set; } = ComplaintStatus.Open;

    [MaxLength(800)]
    public string? AdminNotes { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime? ResolvedAt { get; set; }
}
