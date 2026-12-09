using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Models;

public class VolunteerLocationLog
{
    public long Id { get; set; }

    public int VolunteerTaskId { get; set; }
    public VolunteerTask? VolunteerTask { get; set; }

    [Required]
    public string VolunteerId { get; set; } = string.Empty;
    public ApplicationUser? Volunteer { get; set; }

    [Required]
    [Column(TypeName = "geometry(Point, 4326)")]
    public Point Location { get; set; } = default!;

    public double? AccuracyMeters { get; set; }

    public DateTime RecordedAt { get; set; } = DateTime.UtcNow;
}
