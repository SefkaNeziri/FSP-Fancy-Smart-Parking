namespace ApiGateway.Controllers;

using System.Text.Json;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Entry point for the parking staff mobile app. Every route is forwarded to the Java staff backend,
/// which reads and writes the database.
/// </summary>
[ApiController]
[Route("api/staff")]
public class StaffGatewayController(BackendClient backend) : ControllerBase
{
    private string Staff => backend.StaffService;

    // Staff login: only users with the role STAFF are accepted (checked by the staff backend)
    [HttpPost("login")]
    public Task<IActionResult> Login([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Staff}/api/staff-login", body);

    // Use cases 8 and 9: expected license plate for a parking spot, e.g. "(DK) AB12345"
    [HttpGet("parking-spots/{parkingSpot}")]
    public Task<IActionResult> GetLicensePlate([FromRoute] string parkingSpot) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Staff}/api/parking-spots/{Uri.EscapeDataString(parkingSpot)}");

    // Report an illegally parked car: {licensePlate: "(DK) AB12345", parkingSpot, note}
    [HttpPost("report")]
    public Task<IActionResult> ReportIllegalParking([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Staff}/api/parking-spots/report", body);
}
