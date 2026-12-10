namespace ApiGateway.Controllers;

using System.Globalization;
using System.Text.Json;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;

/// <summary>
/// Entry point for the driver desktop app. Every route is forwarded to the Java driver-service,
/// which stores the data in the database. Errors (e.g. 409 "Spot is not available") are passed on.
/// </summary>
[ApiController]
[Route("api/driver")]
public class DriverGatewayController(BackendClient backend) : ControllerBase
{
    private string Driver => backend.DriverService;

    // ---------------------------------------------------------------- use case 3: account

    // Login: drivers and staff may use the driver app (checked by the driver-service)
    [HttpPost("login")]
    public Task<IActionResult> Login([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Driver}/api/login", body);

    // Register: {email, password, firstName, lastName, phoneNumber, licensePlate, countryCode, brand, model}
    [HttpPost("register")]
    public Task<IActionResult> Register([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Driver}/api/drivers/register", body);

    [HttpGet("{driverId:guid}")]
    public Task<IActionResult> GetProfile(Guid driverId) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/drivers/{driverId}");

    [HttpGet("{driverId:guid}/vehicles")]
    public Task<IActionResult> GetVehicles(Guid driverId) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/drivers/{driverId}/vehicles");

    [HttpPost("{driverId:guid}/vehicles")]
    public Task<IActionResult> AddVehicle(Guid driverId, [FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Driver}/api/drivers/{driverId}/vehicles", body);

    // ---------------------------------------------------------------- use case 1: search parking

    [HttpGet("facilities")]
    public Task<IActionResult> FindNearbyFacilities([FromQuery] double lat, [FromQuery] double lng)
    {
        string latitude = lat.ToString(CultureInfo.InvariantCulture);
        string longitude = lng.ToString(CultureInfo.InvariantCulture);
        return backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/facilities?lat={latitude}&lng={longitude}");
    }

    [HttpGet("facilities/{id:guid}")]
    public Task<IActionResult> GetFacility(Guid id) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/facilities/{id}");

    [HttpGet("facilities/{id:guid}/spots")]
    public Task<IActionResult> GetFacilitySpots(Guid id, [FromQuery] string? status = null)
    {
        string query = string.IsNullOrWhiteSpace(status) ? "" : $"?status={Uri.EscapeDataString(status)}";
        return backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/facilities/{id}/spots{query}");
    }

    // ---------------------------------------------------------------- use cases 2, 5, 6: reservations

    // {driverId, spotId, vehicleId, startTime, durationHours}
    [HttpPost("reservations")]
    public Task<IActionResult> Reserve([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Driver}/api/reservations", body);

    [HttpGet("{driverId:guid}/reservations")]
    public Task<IActionResult> GetReservations(Guid driverId) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/drivers/{driverId}/reservations");

    [HttpGet("reservations/{id:guid}")]
    public Task<IActionResult> GetReservation(Guid id) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/reservations/{id}");

    [HttpPut("reservations/{id:guid}/cancel")]
    public Task<IActionResult> CancelReservation(Guid id) =>
        backend.ForwardAsync(HttpMethod.Put, $"{Driver}/api/reservations/{id}/cancel");

    [HttpGet("reservations/{id:guid}/time-left")]
    public Task<IActionResult> GetTimeLeft(Guid id) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/reservations/{id}/time-left");

    // Notifications (reservation confirmed, time running out, cancelled) are created by the driver-service
    [HttpGet("{driverId:guid}/notifications")]
    public Task<IActionResult> GetNotifications(Guid driverId) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/drivers/{driverId}/notifications");

    // ---------------------------------------------------------------- use case 4: payment

    [HttpGet("payments/methods")]
    public Task<IActionResult> GetPaymentMethods() =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/payments/methods");

    // {reservationId, paymentMethod, cardNumber}
    [HttpPost("payments")]
    public Task<IActionResult> Pay([FromBody] JsonElement body) =>
        backend.ForwardAsync(HttpMethod.Post, $"{Driver}/api/payments", body);

    [HttpGet("payments/{id:guid}/receipt")]
    public Task<IActionResult> GetReceipt(Guid id) =>
        backend.ForwardAsync(HttpMethod.Get, $"{Driver}/api/payments/{id}/receipt");
}
