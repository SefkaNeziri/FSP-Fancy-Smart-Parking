namespace ApiGateway.Controllers;

using System.Globalization;
using System.Net.Http.Json;
using ApiGateway.DTOs;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;
using System.Collections.Concurrent;
using System.Text.Json;

[ApiController]
[Route("api/driver")]
public class DriverGatewayController : ControllerBase
{
    private const string DriverServiceUrl = "http://localhost:9091";

    private static readonly ConcurrentDictionary<string, (Guid DriverId, Guid VehicleId)> LoggedInDrivers = new();
    private readonly HttpClient httpClient;
    private readonly INotificationService notificationService;

    private static void RememberDriver(string email, string profileJson)
    {
        using JsonDocument doc = JsonDocument.Parse(profileJson);
        JsonElement root = doc.RootElement;
        Guid driverId = root.GetProperty("driver").GetProperty("id").GetGuid();
        JsonElement vehicles = root.GetProperty("vehicles");
        if (vehicles.GetArrayLength() == 0) return;
        Guid vehicleId = vehicles[0].GetProperty("id").GetGuid();
        LoggedInDrivers[email.Trim().ToLower()] = (driverId, vehicleId);
    }

    private async Task<Guid?> FindSpotId(string spotNumber)
    {
        var facilities = await httpClient.GetFromJsonAsync<List<FacilityDto>>(
            $"{DriverServiceUrl}/api/facilities?lat=55.86&lng=9.85");
        foreach (var facility in facilities ?? new List<FacilityDto>())
        {
            var spots = await httpClient.GetFromJsonAsync<List<ParkingSpotDto>>(
                $"{DriverServiceUrl}/api/facilities/{facility.Id}/spots");
            var spot = spots?.FirstOrDefault(s => s.SpotNumber == spotNumber);
            if (spot != null) return spot.Id;
        }
        return null;
    }

    public DriverGatewayController(HttpClient httpClient, INotificationService notificationService)
    {
        this.httpClient = httpClient;
        this.notificationService = notificationService;
    }

    // Use Case 1: Search nearby parking facilities from Java driver-service
    [HttpGet("facilities")]
    public async Task<ActionResult<IEnumerable<FacilityDto>>> FindNearbyFacilities(
        [FromQuery] double lat,
        [FromQuery] double lng)
    {
        try
        {
            string latStr = lat.ToString(CultureInfo.InvariantCulture);
            string lngStr = lng.ToString(CultureInfo.InvariantCulture);
            string url = $"{DriverServiceUrl}/api/facilities?lat={latStr}&lng={lngStr}";

            List<FacilityDto>? facilities = await httpClient.GetFromJsonAsync<List<FacilityDto>>(url);
            return Ok(facilities);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }

    // Use Case 1: Get single parking facility details from Java driver-service
    [HttpGet("facilities/{id:guid}")]
    public async Task<ActionResult<FacilityDto>> GetFacility([FromRoute] Guid id)
    {
        try
        {
            string url = $"{DriverServiceUrl}/api/facilities/{id}";
            FacilityDto? facility = await httpClient.GetFromJsonAsync<FacilityDto>(url);
            return Ok(facility);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }

    // Use Case 1: Get spots for a facility from Java driver-service
    [HttpGet("facilities/{id:guid}/spots")]
    public async Task<ActionResult<IEnumerable<ParkingSpotDto>>> GetFacilitySpots(
        [FromRoute] Guid id,
        [FromQuery] string? status = null)
    {
        try
        {
            string url = $"{DriverServiceUrl}/api/facilities/{id}/spots";
            if (!string.IsNullOrWhiteSpace(status))
            {
                url += $"?status={status}";
            }

            List<ParkingSpotDto>? spots = await httpClient.GetFromJsonAsync<List<ParkingSpotDto>>(url);
            return Ok(spots);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }

    [HttpPost("register")]
    public async Task<ActionResult> RegisterDriver([FromBody] DriverRegistrationDto request)
    {
        try
        {
            string displayName = !string.IsNullOrWhiteSpace(request.FullName) ? request.FullName : request.UserName;
            var names = displayName.Split(' ', 2);
            string firstName = names.Length > 0 ? names[0] : "Driver";
            string lastName = names.Length > 1 ? names[1] : "User";

            var javaPayload = new
            {
                email = request.Email,
                password = request.Password,
                firstName = firstName,
                lastName = lastName,
                phoneNumber = "+4500000000",
                licensePlate = !string.IsNullOrWhiteSpace(request.LicensePlate) ? request.LicensePlate : "AB12345",
                brand = "Standard",
                model = "Car"
            };

            HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                $"{DriverServiceUrl}/api/drivers/register", javaPayload);

            string body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return StatusCode((int)response.StatusCode,
                    string.IsNullOrWhiteSpace(body) ? "Registration failed." : body);
            }
            RememberDriver(request.Email, body);
            return Content(body, "application/json");
        }
        catch (Exception e)
        {
            Console.WriteLine($"[DriverGateway] Register forward error: {e.Message}");
            return StatusCode(503, "Could not connect to driver service.");
        }
    }

    // Use Case 3: Login - verify credentials against Java driver-service database
    [HttpPost("login")]
    public async Task<ActionResult> LoginDriver([FromBody] LoginDto request)
    {
        try
        {
            var javaPayload = new { email = request.Email, password = request.Password };

            HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                $"{DriverServiceUrl}/api/login", javaPayload);

            if (response.IsSuccessStatusCode)
            {
                string body = await response.Content.ReadAsStringAsync();
                RememberDriver(request.Email, body);
                return Content(body, "application/json");
            }

            if (response.StatusCode == System.Net.HttpStatusCode.Unauthorized)
            {
                return Unauthorized("Wrong email or password.");
            }

            string errorBody = await response.Content.ReadAsStringAsync();
            return StatusCode((int)response.StatusCode,
                string.IsNullOrWhiteSpace(errorBody) ? "Login failed." : errorBody);
        }
        catch (Exception e)
        {
            Console.WriteLine($"[DriverGateway] Login forward error: {e.Message}");
            return StatusCode(503, "Could not connect to driver database. Please try again.");
        }
    }

    [HttpPost("reserve")]
    public async Task<ActionResult> ReserveParking([FromBody] ReservationDto request)
    {
        try
        {
            if (!LoggedInDrivers.TryGetValue(request.Email.Trim().ToLower(), out var driver))
                return Unauthorized("Driver is not logged in.");

            Guid? spotId = await FindSpotId(request.ParkingSpot);
            if (spotId == null) return NotFound($"Parking spot {request.ParkingSpot} not found.");

            var javaPayload = new
            {
                driverId = driver.DriverId,
                spotId = spotId,
                vehicleId = driver.VehicleId,
                startTime = DateTimeOffset.Now,
                durationHours = request.Hours
            };

            HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                $"{DriverServiceUrl}/api/reservations", javaPayload);
            string body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, body);

            notificationService.SendReservationConfirmation(request.Email, request.ParkingSpot, request.Hours);
            return Content(body, "application/json");
        }
        catch (Exception e)
        {
            Console.WriteLine($"[DriverGateway] Reserve forward error: {e.Message}");
            return StatusCode(503, "Could not connect to driver service.");
        }
    }

    [HttpDelete("cancel")]
    public async Task<ActionResult> CancelReservation([FromQuery] string email, [FromQuery] string parkingSpot)
    {
        try
        {
            if (!LoggedInDrivers.TryGetValue(email.Trim().ToLower(), out var driver))
                return Unauthorized("Driver is not logged in.");

            Guid? spotId = await FindSpotId(parkingSpot);
            if (spotId == null) return NotFound($"Parking spot {parkingSpot} not found.");

            var reservations = await httpClient.GetFromJsonAsync<List<DriverReservationDto>>(
                $"{DriverServiceUrl}/api/drivers/{driver.DriverId}/reservations");
            var active = reservations?.FirstOrDefault(r =>
                r.SpotId == spotId && r.Status != "CANCELLED" && r.Status != "COMPLETED");
            if (active == null) return NotFound("No active reservation for this spot.");

            HttpResponseMessage response = await httpClient.PutAsync(
                $"{DriverServiceUrl}/api/reservations/{active.Id}/cancel", null);
            if (!response.IsSuccessStatusCode)
                return StatusCode((int)response.StatusCode, await response.Content.ReadAsStringAsync());

            notificationService.SendCancellationNotification(email, parkingSpot);
            return NoContent();
        }
        catch (Exception e)
        {
            Console.WriteLine($"[DriverGateway] Cancel forward error: {e.Message}");
            return StatusCode(503, "Could not connect to driver service.");
        }
    }
}
