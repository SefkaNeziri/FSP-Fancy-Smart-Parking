namespace ApiGateway.Controllers;

using System.Text.Json;
using ApiGateway.DTOs;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Entry point for the admin website (Blazor). The routes and JSON shapes match the website's AdminApi.
/// The data is stored in the database through the admin endpoints of the Java driver-service;
/// the gateway converts between the website's format and the backend's format.
/// </summary>
[ApiController]
[Route("api")]
public class AdminGatewayController(BackendClient backend) : ControllerBase
{
    private const string Currency = "DKK";

    private string Admin => $"{backend.DriverService}/api/admin";

    // Database spot_status <-> labels shown in the admin website
    private static readonly Dictionary<string, string> SpotStatusLabels = new()
    {
        ["AVAILABLE"] = "Available",
        ["RESERVED"] = "Booked",
        ["OCCUPIED"] = "In Use",
        ["UNAVAILABLE"] = "Unavailable"
    };

    // ---------------------------------------------------------------- admin login

    // {email, password} - only active ADMIN accounts are accepted
    [HttpPost("admin/login")]
    public Task<IActionResult> Login([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Admin}/login", body);

    // ---------------------------------------------------------------- use case 10: user accounts

    [HttpGet("users")]
    public async Task<IActionResult> GetUsers()
    {
        var (users, error) = await backend.GetDataAsync<List<JavaAdminUser>>(HttpMethod.Get, $"{Admin}/users");
        if (error is not null) return error;

        return Ok(users!.Select(u => new UserAccountDto
        {
            Id = u.Id,
            FullName = $"{u.FirstName} {u.LastName}".Trim(),
            Email = u.Email,
            Role = RoleLabel(u.Role),
            IsActive = u.Active
        }));
    }

    [HttpPatch("users/{id:guid}/status")]
    public Task<IActionResult> SetUserStatus(Guid id, [FromBody] UserStatusDto status) =>
        backend.ForwardAsync(HttpMethod.Patch, $"{Admin}/users/{id}/status", new { active = status.IsActive });

    // ---------------------------------------------------------------- use case 11: prices

    [HttpGet("prices")]
    public async Task<IActionResult> GetPrices()
    {
        var (facilities, error) = await backend.GetDataAsync<List<JavaFacility>>(HttpMethod.Get, $"{Admin}/facilities");
        if (error is not null) return error;

        return Ok(facilities!.Select(ToPriceDto));
    }

    /// <summary>Sets the price of an existing facility, found by its name.</summary>
    [HttpPost("prices")]
    public async Task<IActionResult> CreatePrice([FromBody] ParkingPriceDto price)
    {
        if (ValidatePrice(price) is { } invalid) return invalid;

        var (facility, error) = await FindFacilityAsync(price.FacilityName);
        if (error is not null) return error;

        var (saved, saveError) = await backend.GetDataAsync<JavaFacility>(HttpMethod.Put,
            $"{Admin}/facilities/{facility!.Id}", new { hourlyRate = price.PricePerHour });
        if (saveError is not null) return saveError;

        return Created($"/api/prices/{saved!.Id}", ToPriceDto(saved));
    }

    /// <summary>Changes the facility name and/or price (the id is the facility id).</summary>
    [HttpPut("prices/{id:guid}")]
    public async Task<IActionResult> UpdatePrice(Guid id, [FromBody] ParkingPriceDto price)
    {
        if (ValidatePrice(price) is { } invalid) return invalid;

        var (_, error) = await backend.GetDataAsync<JavaFacility>(HttpMethod.Put,
            $"{Admin}/facilities/{id}", new { name = price.FacilityName, hourlyRate = price.PricePerHour });
        return error ?? NoContent();
    }

    /// <summary>Every facility always has a price, so a price cannot be deleted on its own.</summary>
    [HttpDelete("prices/{id:guid}")]
    public IActionResult DeletePrice(Guid id) =>
        Conflict(Message(409, "Every facility must have a price. Change the price instead of deleting it."));

    // ---------------------------------------------------------------- facilities (needed before spots and prices)

    [HttpGet("admin/facilities")]
    public Task<IActionResult> GetFacilities() =>
        backend.ForwardAsync(HttpMethod.Get, $"{Admin}/facilities");

    // {name, address, latitude, longitude, hourlyRate}
    [HttpPost("admin/facilities")]
    public Task<IActionResult> CreateFacility([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Admin}/facilities", body);

    // ---------------------------------------------------------------- use case 12: parking spots

    [HttpGet("parking-spots")]
    public async Task<IActionResult> GetSpots()
    {
        var (spots, error) = await backend.GetDataAsync<List<JavaAdminSpot>>(HttpMethod.Get, $"{Admin}/spots");
        if (error is not null) return error;

        return Ok(spots!.Select(ToSpotDto));
    }

    [HttpPost("parking-spots")]
    public async Task<IActionResult> CreateSpot([FromBody] AdminParkingSpotDto spot)
    {
        var (request, error) = await ToJavaSpotAsync(spot);
        if (error is not null) return error;

        var (saved, saveError) = await backend.GetDataAsync<JavaAdminSpot>(HttpMethod.Post, $"{Admin}/spots", request);
        if (saveError is not null) return saveError;

        return Created($"/api/parking-spots/{saved!.Id}", ToSpotDto(saved));
    }

    [HttpPut("parking-spots/{id:guid}")]
    public async Task<IActionResult> UpdateSpot(Guid id, [FromBody] AdminParkingSpotDto spot)
    {
        var (request, error) = await ToJavaSpotAsync(spot);
        if (error is not null) return error;

        var (_, saveError) = await backend.GetDataAsync<JavaAdminSpot>(HttpMethod.Put, $"{Admin}/spots/{id}", request);
        return saveError ?? NoContent();
    }

    // A spot that has reservations cannot be deleted (409 from the driver-service)
    [HttpDelete("parking-spots/{id:guid}")]
    public Task<IActionResult> DeleteSpot(Guid id) =>
        backend.ForwardAsync(HttpMethod.Delete, $"{Admin}/spots/{id}");

    // ---------------------------------------------------------------- helpers

    private async Task<(JavaFacility? Facility, IActionResult? Error)> FindFacilityAsync(string name)
    {
        var (facilities, error) = await backend.GetDataAsync<List<JavaFacility>>(HttpMethod.Get, $"{Admin}/facilities");
        if (error is not null) return (null, error);

        JavaFacility? facility = facilities!.FirstOrDefault(f =>
            string.Equals(f.Name.Trim(), name.Trim(), StringComparison.OrdinalIgnoreCase));

        return facility is null
            ? (null, NotFound(Message(404, $"Facility '{name}' does not exist. Create the facility first.")))
            : (facility, null);
    }

    private async Task<(object? Request, IActionResult? Error)> ToJavaSpotAsync(AdminParkingSpotDto spot)
    {
        if (string.IsNullOrWhiteSpace(spot.SpotNumber))
            return (null, BadRequest(Message(400, "Spot number is required")));

        string? status = SpotStatusLabels
            .FirstOrDefault(s => string.Equals(s.Value, spot.Status, StringComparison.OrdinalIgnoreCase)
                              || string.Equals(s.Key, spot.Status, StringComparison.OrdinalIgnoreCase)).Key;
        if (status is null)
            return (null, BadRequest(Message(400, $"Unknown spot status '{spot.Status}'")));

        var (facility, error) = await FindFacilityAsync(spot.FacilityName);
        if (error is not null) return (null, error);

        return (new { facilityId = facility!.Id, spotNumber = spot.SpotNumber, status, accessible = spot.IsAccessible }, null);
    }

    private IActionResult? ValidatePrice(ParkingPriceDto price)
    {
        if (string.IsNullOrWhiteSpace(price.FacilityName))
            return BadRequest(Message(400, "Facility name is required"));
        if (price.PricePerHour < 0)
            return BadRequest(Message(400, "Price cannot be negative"));
        if (!string.Equals(price.Currency, Currency, StringComparison.OrdinalIgnoreCase))
            return BadRequest(Message(400, "Only DKK is supported"));
        return null;
    }

    private static ParkingPriceDto ToPriceDto(JavaFacility f) => new()
    {
        Id = f.Id,
        FacilityName = f.Name,
        PricePerHour = f.HourlyRate,
        Currency = Currency
    };

    private static AdminParkingSpotDto ToSpotDto(JavaAdminSpot s) => new()
    {
        Id = s.Id,
        FacilityName = s.FacilityName ?? "",
        SpotNumber = s.SpotNumber,
        Status = SpotStatusLabels.TryGetValue(s.Status, out string? label) ? label : s.Status,
        IsAccessible = s.Accessible
    };

    /// <summary>"DRIVER" -> "Driver"</summary>
    private static string RoleLabel(string role) =>
        string.IsNullOrEmpty(role) ? role : role[..1].ToUpperInvariant() + role[1..].ToLowerInvariant();

    private static object Message(int status, string message) => new { status, message };
}
