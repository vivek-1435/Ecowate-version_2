using FoodBridge.Web.Models;

namespace FoodBridge.Web.ViewModels;

public class AdminDashboardViewModel
{
    public int TotalUsers { get; set; }
    public int VerifiedUsers { get; set; }
    public int TotalDonors { get; set; }
    public int TotalRecipients { get; set; }
    public int TotalVolunteers { get; set; }

    public int TotalListings { get; set; }
    public int AvailableListings { get; set; }
    public int ActiveDeliveries { get; set; }
    public int CompletedDonations { get; set; }
    public int OpenComplaints { get; set; }

    public List<FoodListing> RecentListings { get; set; } = [];
    public List<VolunteerTask> ActiveVolunteerTasks { get; set; } = [];
}
