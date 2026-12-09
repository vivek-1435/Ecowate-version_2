using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Models;

public class DonationClaim
{
    public int Id { get; set; }

    public int FoodListingId { get; set; }
    public FoodListing? FoodListing { get; set; }

    [Required]
    public string RecipientId { get; set; } = string.Empty;
    public ApplicationUser? Recipient { get; set; }

    public bool NeedsVolunteer { get; set; } = true;

    [Required, MaxLength(300)]
    public string DropoffAddress { get; set; } = string.Empty;

    [Required]
    [Column(TypeName = "geometry(Point, 4326)")]
    public Point DropoffLocation { get; set; } = default!;

    [MaxLength(600)]
    public string? Notes { get; set; }

    public ClaimStatus Status { get; set; } = ClaimStatus.PendingPickup;

    public bool DonorConfirmedPickup { get; set; }
    public DateTime? DonorConfirmedPickupAt { get; set; }

    public bool RecipientConfirmedDelivery { get; set; }
    public DateTime? RecipientConfirmedDeliveryAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public VolunteerTask? VolunteerTask { get; set; }

    [NotMapped]
    public double DropoffLatitude => DropoffLocation?.Y ?? 0;

    [NotMapped]
    public double DropoffLongitude => DropoffLocation?.X ?? 0;
}
