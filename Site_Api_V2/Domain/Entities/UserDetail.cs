namespace Site_Api_V2.Domain.Entities;

/// <summary>Application user account persisted in dbo.UserDetails.</summary>
public sealed class UserDetail
{
    public required string Id { get; set; }
    public required string FullName { get; set; }
    public string? Gender { get; set; }
    public required string ContactNumber { get; set; }
    public string? EmergencyContact { get; set; }
    public required string Email { get; set; }
    public required string Role { get; set; }
    public DateTime? DOB { get; set; }
    public string? Address { get; set; }
    public DateTime? JoiningDate { get; set; }
    public string? AadharNumber { get; set; }
    public string? PanNumber { get; set; }
    public string? BloodGroup { get; set; }
    public string? LicenseNumber { get; set; }
    public DateTime? LicenseValidity { get; set; }
    public int? DrivingExperience { get; set; }
    public string? Remarks { get; set; }
    public string? UserPhotoPath { get; set; }
    public string? UserAdharPhotoPath { get; set; }
    public string Status { get; set; } = "Active";
    public required string Password { get; set; }
    public DateTime CreatedDateTime { get; set; } = DateTime.UtcNow;
    public string? CreatedBy { get; set; }

    public ICollection<UserSiteAssignment> SiteAssignments { get; set; } = [];
}
