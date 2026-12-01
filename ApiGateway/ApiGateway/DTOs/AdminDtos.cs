namespace ApiGateway.DTOs;

public class AdminSpotDto
{
    public string SpotNumber { get; set; } = "";
    public string SpotType { get; set; } = "REGULAR";
    public Guid FacilityId { get; set; }
}

public class AdminFacilityDto
{
    public string Name { get; set; } = "";
    public string Address { get; set; } = "";
    public double Latitude { get; set; }
    public double Longitude { get; set; }
    public double HourlyRate { get; set; }
}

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
