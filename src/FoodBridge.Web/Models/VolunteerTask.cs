using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Models;

public class VolunteerTask
{
    public int Id { get; set; }

    public int DonationClaimId { get; set; }
    public DonationClaim? DonationClaim { get; set; }

    public string? VolunteerId { get; set; }
    public ApplicationUser? Volunteer { get; set; }

    public VolunteerTaskStatus Status { get; set; } = VolunteerTaskStatus.Open;

    public bool GpsConsentGranted { get; set; }

    [Column(TypeName = "geometry(Point, 4326)")]
    public Point? LastKnownLocation { get; set; }

    public DateTime? LastLocationUpdatedAt { get; set; }

    public bool VolunteerConfirmedPickup { get; set; }
    public bool VolunteerConfirmedDelivery { get; set; }

    public DateTime? AcceptedAt { get; set; }
    public DateTime? PickedUpAt { get; set; }
    public DateTime? CompletedAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public ICollection<VolunteerLocationLog> LocationLogs { get; set; } = [];
    public ICollection<VolunteerTaskRejection> Rejections { get; set; } = [];

    [NotMapped]
    public double? LastLatitude => LastKnownLocation?.Y;

    [NotMapped]
    public double? LastLongitude => LastKnownLocation?.X;
}
