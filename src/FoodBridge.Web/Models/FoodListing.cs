using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Models;

public class FoodListing
{
    public int Id { get; set; }

    [Required]
    public string DonorId { get; set; } = string.Empty;
    public ApplicationUser? Donor { get; set; }

    [Required, MaxLength(160)]
    public string Title { get; set; } = string.Empty;

    [Required, MaxLength(80)]
    public string FoodCategory { get; set; } = "Cooked Meals";

    [Range(0.1, 100000)]
    public decimal QuantityAmount { get; set; }

    [Required, MaxLength(40)]
    public string QuantityUnit { get; set; } = "portions";

    [Required, MaxLength(1500)]
    public string Description { get; set; } = string.Empty;

    [MaxLength(200)]
    public string? DietaryNotes { get; set; }

    public DateTime ExpiryTime { get; set; }
    public DateTime PickupDeadline { get; set; }

    [Required, MaxLength(300)]
    public string PickupAddress { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "geometry(Point, 4326)")]
    public Point PickupLocation { get; set; } = default!;

    public ListingStatus Status { get; set; } = ListingStatus.Available;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;

    public DonationClaim? Claim { get; set; }

    [NotMapped]
    public double Latitude => PickupLocation?.Y ?? 0;

    [NotMapped]
    public double Longitude => PickupLocation?.X ?? 0;
}
