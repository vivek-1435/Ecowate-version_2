using FoodBridge.Web.Models;
using FoodBridge.Web.Services;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace FoodBridge.Web.Data;

public static class SeedData
{
    public static async Task InitializeAsync(
        IServiceProvider services,
        bool seedDemoData,
        string? bootstrapAdminEmail,
        string? bootstrapAdminPassword)
    {
        using var scope = services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<ApplicationUser>>();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole>>();
        var logger = scope.ServiceProvider.GetRequiredService<ILoggerFactory>().CreateLogger("SeedData");

        await db.Database.EnsureCreatedAsync();

        foreach (var roleName in Enum.GetNames<UserRole>())
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new IdentityRole(roleName));
            }
        }

        if (!seedDemoData)
        {
            if (!string.IsNullOrWhiteSpace(bootstrapAdminEmail))
            {
                await EnsureBootstrapAdminAsync(
                    userManager,
                    bootstrapAdminEmail.Trim(),
                    bootstrapAdminPassword,
                    logger);
            }
            else if (!string.IsNullOrWhiteSpace(bootstrapAdminPassword))
                throw new InvalidOperationException("Set BOOTSTRAP_ADMIN_EMAIL when providing BOOTSTRAP_ADMIN_PASSWORD.");
            else if (!(await userManager.GetUsersInRoleAsync(UserRole.Admin.ToString())).Any())
                throw new InvalidOperationException("No administrator exists. Set BOOTSTRAP_ADMIN_EMAIL and BOOTSTRAP_ADMIN_PASSWORD for the initial deployment.");

            return;
        }

        var admin = await EnsureUserAsync(
            userManager,
            email: "admin@foodbridge.org",
            password: "Password123!",
            fullName: "Platform Administrator",
            role: UserRole.Admin,
            orgName: "FoodBridge Ops",
            address: "100 Civic Center Plaza, San Francisco, CA",
            lat: 37.7793,
            lng: -122.4193,
            isVerified: true,
            logger: logger);

        var donor1 = await EnsureUserAsync(
            userManager,
            email: "donor@foodbridge.org",
            password: "Password123!",
            fullName: "Elena Rossi",
            role: UserRole.Donor,
            orgName: "Latteria Community Kitchen",
            address: "3200 16th St, San Francisco, CA",
            lat: 37.7649,
            lng: -122.4239,
            isVerified: true,
            logger: logger);

        var donor2 = await EnsureUserAsync(
            userManager,
            email: "bakery@foodbridge.org",
            password: "Password123!",
            fullName: "Marcus Chen",
            role: UserRole.Donor,
            orgName: "Golden Crust Artisan Bakery",
            address: "545 Valencia St, San Francisco, CA",
            lat: 37.7640,
            lng: -122.4219,
            isVerified: true,
            logger: logger);

        var recipient1 = await EnsureUserAsync(
            userManager,
            email: "recipient@foodbridge.org",
            password: "Password123!",
            fullName: "Priya Nair",
            role: UserRole.Recipient,
            orgName: "Bayview Hope Shelter",
            address: "1750 McKinnon Ave, San Francisco, CA",
            lat: 37.7375,
            lng: -122.3908,
            isVerified: true,
            logger: logger);

        var volunteer1 = await EnsureUserAsync(
            userManager,
            email: "volunteer@foodbridge.org",
            password: "Password123!",
            fullName: "Liam O'Connor",
            role: UserRole.Volunteer,
            orgName: "City Cycle Relief",
            address: "880 Market St, San Francisco, CA",
            lat: 37.7848,
            lng: -122.4074,
            isVerified: true,
            logger: logger);

        if (!await db.FoodListings.AnyAsync() && donor1 is not null && donor2 is not null && recipient1 is not null && volunteer1 is not null)
        {
            var now = DateTime.UtcNow;
            var listing1 = new FoodListing
            {
                DonorId = donor1.Id,
                Title = "Warm Pasta Trays & Roasted Vegetables",
                FoodCategory = "Cooked Meals",
                QuantityAmount = 40,
                QuantityUnit = "portions",
                Description = "Freshly prepared penne marinara and seasonal roasted vegetables packed in insulated catering trays.",
                DietaryNotes = "Vegetarian, Nut-Free",
                ExpiryTime = now.AddHours(10),
                PickupDeadline = now.AddHours(5),
                PickupAddress = "3200 16th St, San Francisco, CA",
                PickupLocation = GeospatialService.CreatePoint(37.7649, -122.4239),
                Status = ListingStatus.Available,
                CreatedAt = now.AddMinutes(-40),
                UpdatedAt = now.AddMinutes(-40)
            };

            var listing2 = new FoodListing
            {
                DonorId = donor2.Id,
                Title = "Assorted Sourdough Loaves & Pastries",
                FoodCategory = "Bakery",
                QuantityAmount = 28,
                QuantityUnit = "loaves/boxes",
                Description = "Day-end surplus artisan sourdough loaves, croissants, and whole-wheat rolls in sealed food-grade bags.",
                DietaryNotes = "Vegetarian",
                ExpiryTime = now.AddHours(24),
                PickupDeadline = now.AddHours(6),
                PickupAddress = "545 Valencia St, San Francisco, CA",
                PickupLocation = GeospatialService.CreatePoint(37.7640, -122.4219),
                Status = ListingStatus.Available,
                CreatedAt = now.AddMinutes(-25),
                UpdatedAt = now.AddMinutes(-25)
            };

            var listing3 = new FoodListing
            {
                DonorId = donor1.Id,
                Title = "Fresh Organic Produce Crates",
                FoodCategory = "Produce",
                QuantityAmount = 18,
                QuantityUnit = "kg",
                Description = "Mixed tomatoes, leafy greens, apples, and carrots ready for community kitchen distribution.",
                DietaryNotes = "Vegan, Gluten-Free",
                ExpiryTime = now.AddHours(36),
                PickupDeadline = now.AddHours(8),
                PickupAddress = "1420 Polk St, San Francisco, CA",
                PickupLocation = GeospatialService.CreatePoint(37.7897, -122.4207),
                Status = ListingStatus.Assigned,
                CreatedAt = now.AddHours(-2),
                UpdatedAt = now.AddMinutes(-15)
            };

            db.FoodListings.AddRange(listing1, listing2, listing3);
            await db.SaveChangesAsync();

            var activeClaim = new DonationClaim
            {
                FoodListingId = listing3.Id,
                RecipientId = recipient1.Id,
                NeedsVolunteer = true,
                DropoffAddress = "1750 McKinnon Ave, San Francisco, CA",
                DropoffLocation = GeospatialService.CreatePoint(37.7375, -122.3908),
                Notes = "Please ring the community kitchen side bell upon arrival.",
                Status = ClaimStatus.InProgress,
                CreatedAt = now.AddHours(-1)
            };
            db.DonationClaims.Add(activeClaim);
            await db.SaveChangesAsync();

            var activeTask = new VolunteerTask
            {
                DonationClaimId = activeClaim.Id,
                VolunteerId = volunteer1.Id,
                Status = VolunteerTaskStatus.Accepted,
                GpsConsentGranted = true,
                LastKnownLocation = GeospatialService.CreatePoint(37.7810, -122.4150),
                LastLocationUpdatedAt = now.AddMinutes(-2),
                AcceptedAt = now.AddMinutes(-20),
                CreatedAt = now.AddHours(-1)
            };
            db.VolunteerTasks.Add(activeTask);
            await db.SaveChangesAsync();
        }
    }

    private static async Task EnsureBootstrapAdminAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string? password,
        ILogger logger)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
        {
            if (!await userManager.IsInRoleAsync(existing, UserRole.Admin.ToString()))
                throw new InvalidOperationException($"Bootstrap account {email} already exists but is not an administrator.");

            return;
        }

        if (string.IsNullOrWhiteSpace(password))
            throw new InvalidOperationException($"Bootstrap administrator {email} does not exist; provide BOOTSTRAP_ADMIN_PASSWORD for the first deployment.");

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = "FoodBridge Administrator",
            Role = UserRole.Admin,
            OrganizationName = "FoodBridge Operations",
            IsVerified = true,
            IsActive = true,
            CreatedAt = DateTime.UtcNow
        };

        var createResult = await userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
        {
            var errors = string.Join("; ", createResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not create bootstrap administrator: {errors}");
        }

        var roleResult = await userManager.AddToRoleAsync(user, UserRole.Admin.ToString());
        if (!roleResult.Succeeded)
        {
            var errors = string.Join("; ", roleResult.Errors.Select(error => error.Description));
            throw new InvalidOperationException($"Could not assign administrator role: {errors}");
        }

        logger.LogInformation("Created the initial FoodBridge administrator account {Email}.", email);
    }

    private static async Task<ApplicationUser?> EnsureUserAsync(
        UserManager<ApplicationUser> userManager,
        string email,
        string password,
        string fullName,
        UserRole role,
        string orgName,
        string address,
        double lat,
        double lng,
        bool isVerified,
        ILogger logger)
    {
        var existing = await userManager.FindByEmailAsync(email);
        if (existing is not null)
            return existing;

        var user = new ApplicationUser
        {
            UserName = email,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            Role = role,
            OrganizationName = orgName,
            Address = address,
            DefaultLocation = GeospatialService.CreatePoint(lat, lng),
            IsVerified = isVerified,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            logger.LogWarning("Failed seeding {Email}: {Errors}", email, string.Join(", ", result.Errors.Select(e => e.Description)));
            return null;
        }

        await userManager.AddToRoleAsync(user, role.ToString());
        return user;
    }
}
