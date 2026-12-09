using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.AspNetCore.Identity;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Models;

public class ApplicationUser : IdentityUser
{
    [Required, MaxLength(120)]
    public string FullName { get; set; } = string.Empty;

    public UserRole Role { get; set; }

    [MaxLength(160)]
    public string? OrganizationName { get; set; }

    [MaxLength(300)]
    public string? Address { get; set; }

    [Column(TypeName = "geometry(Point, 4326)")]
    public Point? DefaultLocation { get; set; }

    public bool IsVerified { get; set; }

    public bool IsActive { get; set; } = true;

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    [NotMapped]
    public double? Latitude => DefaultLocation?.Y;

    [NotMapped]
    public double? Longitude => DefaultLocation?.X;

    public ICollection<FoodListing> FoodListings { get; set; } = [];
    public ICollection<DonationClaim> Claims { get; set; } = [];
    public ICollection<VolunteerTask> VolunteerTasks { get; set; } = [];
}
