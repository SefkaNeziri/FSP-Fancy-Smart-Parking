namespace ApiGateway.DTOs;

// ---------------------------------------------------------------- shapes used by the admin website (Blazor)

public class UserAccountDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "Driver";
    public bool IsActive { get; set; } = true;
}

public class UserStatusDto
{
    public bool IsActive { get; set; }
}

/// <summary>A price is the hourly rate of one parking facility (always DKK).</summary>
public class ParkingPriceDto
{
    public Guid Id { get; set; }
    public string FacilityName { get; set; } = "";
    public decimal PricePerHour { get; set; }
    public string Currency { get; set; } = "DKK";
}

public class AdminParkingSpotDto
{
    public Guid Id { get; set; }
    public string FacilityName { get; set; } = "";
    public string SpotNumber { get; set; } = "";
    public string Status { get; set; } = "Available";
    public bool IsAccessible { get; set; }
}

// ---------------------------------------------------------------- shapes returned by the Java driver-service

public record JavaAdminUser(Guid Id, string? FirstName, string? LastName, string Email, string Role, bool Active);

public record JavaFacility(Guid Id, string Name, string Address, double Latitude, double Longitude, decimal HourlyRate);

public record JavaAdminSpot(Guid Id, Guid FacilityId, string? FacilityName, string SpotNumber, string Status, bool Accessible);
