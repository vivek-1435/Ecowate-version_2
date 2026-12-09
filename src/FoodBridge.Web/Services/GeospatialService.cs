using FoodBridge.Web.Data;
using FoodBridge.Web.Models;
using Microsoft.EntityFrameworkCore;
using NetTopologySuite;
using NetTopologySuite.Geometries;

namespace FoodBridge.Web.Services;

public record NearbyListingResult(FoodListing Listing, double? DistanceKm);

public class GeospatialService(ApplicationDbContext db)
{
    private static readonly GeometryFactory GeometryFactory =
        NtsGeometryServices.Instance.CreateGeometryFactory(srid: 4326);

    public static Point CreatePoint(double latitude, double longitude) =>
        GeometryFactory.CreatePoint(new Coordinate(longitude, latitude));

    public static double CalculateHaversineKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double EarthRadiusKm = 6371.0;
        var dLat = DegreesToRadians(lat2 - lat1);
        var dLon = DegreesToRadians(lon2 - lon1);
        var a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                Math.Cos(DegreesToRadians(lat1)) * Math.Cos(DegreesToRadians(lat2)) *
                Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        var c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1 - a));
        return Math.Round(EarthRadiusKm * c, 2);
    }

    /// <summary>
    /// Discovers available food listings using PostGIS ST_DWithin / ST_Distance on WGS84 geography.
    /// </summary>
    public async Task<List<NearbyListingResult>> FindAvailableListingsAsync(
        double? latitude,
        double? longitude,
        double radiusKm = 25,
        string? category = null,
        string? searchQuery = null)
    {
        var now = DateTime.UtcNow;
        IQueryable<FoodListing> query;

        if (latitude.HasValue && longitude.HasValue)
        {
            var radiusMeters = Math.Max(0.5, radiusKm) * 1000.0;
            var lat = latitude.Value;
            var lng = longitude.Value;

            query = db.FoodListings
                .FromSqlInterpolated($@"
                    SELECT * FROM ""FoodListings""
                    WHERE ""Status"" = {(int)ListingStatus.Available}
                      AND ""PickupDeadline"" > {now}
                      AND ST_DWithin(
                            ""PickupLocation""::geography,
                            ST_SetSRID(ST_MakePoint({lng}, {lat}), 4326)::geography,
                            {radiusMeters}
                          )
                    ORDER BY ST_Distance(
                        ""PickupLocation""::geography,
                        ST_SetSRID(ST_MakePoint({lng}, {lat}), 4326)::geography
                    ) ASC");
        }
        else
        {
            query = db.FoodListings
                .Where(f => f.Status == ListingStatus.Available && f.PickupDeadline > now)
                .OrderByDescending(f => f.CreatedAt);
        }

        if (!string.IsNullOrWhiteSpace(category) && !category.Equals("All", StringComparison.OrdinalIgnoreCase))
        {
            query = query.Where(f => f.FoodCategory == category);
        }

        if (!string.IsNullOrWhiteSpace(searchQuery))
        {
            var term = searchQuery.Trim().ToLower();
            query = query.Where(f =>
                f.Title.ToLower().Contains(term) ||
                f.Description.ToLower().Contains(term) ||
                f.PickupAddress.ToLower().Contains(term));
        }

        var listings = await query
            .Include(f => f.Donor)
            .AsNoTracking()
            .ToListAsync();

        var results = listings.Select(f =>
        {
            double? dist = (latitude.HasValue && longitude.HasValue)
                ? CalculateHaversineKm(latitude.Value, longitude.Value, f.Latitude, f.Longitude)
                : null;
            return new NearbyListingResult(f, dist);
        });

        return (latitude.HasValue && longitude.HasValue)
            ? results.OrderBy(r => r.DistanceKm).ToList()
            : results.ToList();
    }

    private static double DegreesToRadians(double degrees) => degrees * Math.PI / 180.0;
}
