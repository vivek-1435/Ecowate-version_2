namespace FoodBridge.Web.Models;

public enum UserRole
{
    Donor = 0,
    Recipient = 1,
    Volunteer = 2,
    Admin = 3
}

public enum ListingStatus
{
    Available = 0,
    Claimed = 1,
    Assigned = 2,
    PickedUp = 3,
    InTransit = 4,
    Completed = 5,
    Expired = 6,
    Cancelled = 7
}

public enum ClaimStatus
{
    PendingPickup = 0,
    VolunteerRequested = 1,
    InProgress = 2,
    Delivered = 3,
    Completed = 4,
    Cancelled = 5
}

public enum VolunteerTaskStatus
{
    Open = 0,
    Accepted = 1,
    PickedUp = 2,
    InTransit = 3,
    Completed = 4,
    Cancelled = 5
}

public enum ComplaintStatus
{
    Open = 0,
    UnderReview = 1,
    Resolved = 2,
    Dismissed = 3
}
