namespace AdminBackend.Dtos;

// The JSON shapes match the models of the Blazor admin website (SmartParkingAdmin.Models).

public sealed class UserAccountDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
    public bool IsActive { get; set; }
}

public sealed class UserStatusDto
{
    public bool IsActive { get; set; }
}

/// <summary>A price is the hourly rate of one parking facility.</summary>
public sealed class ParkingPriceDto
{
    public Guid Id { get; set; }
    public string FacilityName { get; set; } = "";
    public decimal PricePerHour { get; set; }
    public string Currency { get; set; } = "DKK";
}

public sealed class ParkingSpotDto
{
    public Guid Id { get; set; }
    public string FacilityName { get; set; } = "";
    public string SpotNumber { get; set; } = "";
    public string Status { get; set; } = "Available";
    public bool IsAccessible { get; set; }
}

public sealed class FacilityDto
{
    public Guid Id { get; set; }
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public decimal PricePerHour { get; set; }
}

public sealed class AdminLoginDto
{
    public string Email { get; set; } = "";
    public string Password { get; set; } = "";
}

public sealed class AdminLoginResultDto
{
    public Guid Id { get; set; }
    public string FullName { get; set; } = "";
    public string Email { get; set; } = "";
    public string Role { get; set; } = "";
}
