using System.ComponentModel.DataAnnotations;
using FoodBridge.Web.Models;
using FoodBridge.Web.Services;

namespace FoodBridge.Web.ViewModels;

public class CreateFoodListingViewModel
{
    [Required, MaxLength(160)]
    [Display(Name = "Food Title")]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    [Display(Name = "Food Category")]
    public string FoodCategory { get; set; } = "Cooked Meals";

    [Range(0.1, 100000)]
    [Display(Name = "Quantity")]
    public decimal QuantityAmount { get; set; } = 10;

    [Required, MaxLength(40)]
    [Display(Name = "Unit")]
    public string QuantityUnit { get; set; } = "portions";

    [Required, MaxLength(1500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    [Display(Name = "Dietary / Allergen Notes")]
    public string? DietaryNotes { get; set; }

    [Required]
    [Display(Name = "Expiry Date & Time (UTC)")]
    public DateTime ExpiryTime { get; set; } = DateTime.UtcNow.AddHours(12);

    [Required]
    [Display(Name = "Pickup Deadline (UTC)")]
    public DateTime PickupDeadline { get; set; } = DateTime.UtcNow.AddHours(6);

    [Required, MaxLength(300)]
    [Display(Name = "Pickup Address")]
    public string PickupAddress { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double Latitude { get; set; } = 37.7749;

    [Range(-180, 180)]
    public double Longitude { get; set; } = -122.4194;
}

public class DiscoverListingsViewModel
{
    public double? SearchLatitude { get; set; }
    public double? SearchLongitude { get; set; }
    public double RadiusKm { get; set; } = 25;
    public string? Category { get; set; }
    public string? Query { get; set; }
    public List<NearbyListingResult> Results { get; set; } = [];
}

public class ClaimFoodViewModel
{
    public int FoodListingId { get; set; }

    [Display(Name = "Request Volunteer Pickup & Delivery")]
    public bool NeedsVolunteer { get; set; } = true;

    [Required, MaxLength(300)]
    [Display(Name = "Drop-off Address")]
    public string DropoffAddress { get; set; } = string.Empty;

    [Range(-90, 90)]
    public double DropoffLatitude { get; set; } = 37.7749;

    [Range(-180, 180)]
    public double DropoffLongitude { get; set; } = -122.4194;

    [MaxLength(600)]
    [Display(Name = "Delivery / Coordination Notes")]
    public string? Notes { get; set; }
}

public class SubmitComplaintViewModel
{
    public int? FoodListingId { get; set; }
    public string? ReportedUserId { get; set; }

    [Required, MaxLength(80)]
    public string Category { get; set; } = "Food Quality";

    [Required, MaxLength(1200)]
    public string Description { get; set; } = string.Empty;
}
