namespace ApiGateway.Controllers;

using ApiGateway.DTOs;
using Microsoft.AspNetCore.Mvc;

[ApiController]
[Route("api")]
public class AdminGatewayController : ControllerBase
{
    private static readonly List<AdminFacilityDto> ManagedFacilities = new();
    private static readonly List<AdminSpotDto> ManagedSpots = new();

    private static readonly List<UserAccountDto> Users = new()
    {
        new UserAccountDto { Id = Guid.NewGuid(), FullName = "Maciej Religa", Email = "maciej@fsp.dk", Role = "Admin", IsActive = true },
        new UserAccountDto { Id = Guid.NewGuid(), FullName = "Sefka Neziri", Email = "sefka@fsp.dk", Role = "Driver", IsActive = true },
        new UserAccountDto { Id = Guid.NewGuid(), FullName = "Christian Eld", Email = "christian@fsp.dk", Role = "Staff", IsActive = true }
    };

    private static readonly List<ParkingPriceDto> Prices = new()
    {
        new ParkingPriceDto { Id = Guid.NewGuid(), FacilityName = "City Center", PricePerHour = 20m, Currency = "DKK" },
        new ParkingPriceDto { Id = Guid.NewGuid(), FacilityName = "Shopping Mall", PricePerHour = 15m, Currency = "DKK" },
        new ParkingPriceDto { Id = Guid.NewGuid(), FacilityName = "University", PricePerHour = 10m, Currency = "DKK" }
    };

    private static readonly List<AdminParkingSpotDto> BlazorSpots = new()
    {
        new AdminParkingSpotDto { Id = Guid.NewGuid(), FacilityName = "City Center", SpotNumber = "A1", Status = "Available", IsAccessible = true },
        new AdminParkingSpotDto { Id = Guid.NewGuid(), FacilityName = "City Center", SpotNumber = "A2", Status = "Available", IsAccessible = false },
        new AdminParkingSpotDto { Id = Guid.NewGuid(), FacilityName = "Shopping Mall", SpotNumber = "B1", Status = "Occupied", IsAccessible = false }
    };

    // --- Legacy /api/admin endpoints ---

    [HttpPost("admin/facilities")]
    public ActionResult<AdminFacilityDto> CreateFacility([FromBody] AdminFacilityDto dto)
    {
        ManagedFacilities.Add(dto);
        Console.WriteLine($"[AdminGateway] New parking facility created: {dto.Name} ({dto.HourlyRate} EUR/h)");
        return Created($"/api/admin/facilities/{dto.Name}", dto);
    }

    [HttpPost("admin/spots")]
    public ActionResult<AdminSpotDto> AddSpot([FromBody] AdminSpotDto dto)
    {
        ManagedSpots.Add(dto);
        Console.WriteLine($"[AdminGateway] New parking spot added: {dto.SpotNumber} to facility {dto.FacilityId}");
        return Created($"/api/admin/spots/{dto.SpotNumber}", dto);
    }

    [HttpGet("admin/spots")]
    public ActionResult<IEnumerable<AdminSpotDto>> GetLegacySpots()
    {
        return Ok(ManagedSpots);
    }

    // --- Blazor Admin Web App endpoints: Users ---

    [HttpGet("users")]
    public ActionResult<IEnumerable<UserAccountDto>> GetUsers()
    {
        return Ok(Users);
    }

    [HttpPatch("users/{id:guid}/status")]
    public ActionResult SetUserStatus(Guid id, [FromBody] UserStatusDto status)
    {
        var user = Users.FirstOrDefault(u => u.Id == id);
        if (user == null) return NotFound();
        user.IsActive = status.IsActive;
        return NoContent();
    }

    // --- Blazor Admin Web App endpoints: Prices ---

    [HttpGet("prices")]
    public ActionResult<IEnumerable<ParkingPriceDto>> GetPrices()
    {
        return Ok(Prices);
    }

    [HttpPost("prices")]
    public ActionResult<ParkingPriceDto> CreatePrice([FromBody] ParkingPriceDto price)
    {
        price.Id = Guid.NewGuid();
        Prices.Add(price);
        return Created($"/api/prices/{price.Id}", price);
    }

    [HttpPut("prices/{id:guid}")]
    public ActionResult UpdatePrice(Guid id, [FromBody] ParkingPriceDto updated)
    {
        var existing = Prices.FirstOrDefault(p => p.Id == id);
        if (existing == null) return NotFound();
        existing.FacilityName = updated.FacilityName;
        existing.PricePerHour = updated.PricePerHour;
        existing.Currency = updated.Currency;
        return NoContent();
    }

    [HttpDelete("prices/{id:guid}")]
    public ActionResult DeletePrice(Guid id)
    {
        Prices.RemoveAll(p => p.Id == id);
        return NoContent();
    }

    // --- Blazor Admin Web App endpoints: Parking Spots ---

    [HttpGet("parking-spots")]
    public ActionResult<IEnumerable<AdminParkingSpotDto>> GetSpots()
    {
        return Ok(BlazorSpots);
    }

    [HttpPost("parking-spots")]
    public ActionResult<AdminParkingSpotDto> CreateSpot([FromBody] AdminParkingSpotDto spot)
    {
        spot.Id = Guid.NewGuid();
        BlazorSpots.Add(spot);
        return Created($"/api/parking-spots/{spot.Id}", spot);
    }

    [HttpPut("parking-spots/{id:guid}")]
    public ActionResult UpdateSpot(Guid id, [FromBody] AdminParkingSpotDto updated)
    {
        var existing = BlazorSpots.FirstOrDefault(s => s.Id == id);
        if (existing == null) return NotFound();
        existing.FacilityName = updated.FacilityName;
        existing.SpotNumber = updated.SpotNumber;
        existing.Status = updated.Status;
        existing.IsAccessible = updated.IsAccessible;
        return NoContent();
    }

    [HttpDelete("parking-spots/{id:guid}")]
    public ActionResult DeleteSpot(Guid id)
    {
        BlazorSpots.RemoveAll(s => s.Id == id);
        return NoContent();
    }
}
