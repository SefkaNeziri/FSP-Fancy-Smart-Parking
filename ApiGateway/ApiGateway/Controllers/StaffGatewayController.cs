namespace ApiGateway.Controllers;

using System.Net.Http.Json;
using ApiGateway.DTOs;
using Microsoft.AspNetCore.Mvc;
using System.Net;

[ApiController]
[Route("api/staff")]
public class StaffGatewayController : ControllerBase
{
    private const string StaffServiceUrl = "http://localhost:9092";

    private readonly HttpClient httpClient;

    public StaffGatewayController(HttpClient httpClient)
    {
        this.httpClient = httpClient;
    }

    // Use Case 8 & 9: Get expected license plate for a parking spot from Java staff backend
  [HttpGet("parking-spots/{parkingSpot}")]
  [HttpGet("/api/parking-spots/{parkingSpot}")]
  public async Task<ActionResult<string>> GetLicensePlate([FromRoute] string parkingSpot)
    {
        try
        {
            string url = $"{StaffServiceUrl}/api/parking-spots/{parkingSpot}";
            HttpResponseMessage response = await httpClient.GetAsync(url);

            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                return NotFound($"Parking spot {parkingSpot} does not exist.");
            }

            response.EnsureSuccessStatusCode();
            string licensePlate = await response.Content.ReadAsStringAsync();
            return Ok(licensePlate);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }

    // Report illegally parked car to Java staff backend
    [HttpPost("report")]
    [HttpPost("/api/parking-spots/report")]
    public async Task<ActionResult> ReportIllegalParking([FromBody] IllegalParkingReportDto report)
    {
        try
        {
            string url = $"{StaffServiceUrl}/api/parking-spots/report";
            HttpResponseMessage response = await httpClient.PostAsJsonAsync(url, report);
            response.EnsureSuccessStatusCode();
            return Ok(report);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }

    [HttpPost("scan")]
    public ActionResult<ScanParkedCarDto> ScanParkedCar([FromBody] ScanParkedCarDto request)
    {
        try
        {
            return Ok(request);
        }
        catch (Exception e)
        {
            Console.WriteLine(e);
            return StatusCode(500, e.Message);
        }
    }
    [HttpPost("login")]
    [HttpPost("/api/staff-login")]
    public async Task<ActionResult> LoginStaff([FromBody] LoginDto request)
    {
        try
        {
            var javaPayload = new { email = request.Email, password = request.Password };
            HttpResponseMessage response = await httpClient.PostAsJsonAsync(
                $"{StaffServiceUrl}/api/staff-login", javaPayload);

            string body = await response.Content.ReadAsStringAsync();

            if (response.IsSuccessStatusCode) return Ok(body);
            if (response.StatusCode == HttpStatusCode.Unauthorized) return Unauthorized(body);
            return StatusCode((int)response.StatusCode, body);
        }
        catch (Exception e)
        {
            Console.WriteLine($"[StaffGateway] Login forward error: {e.Message}");
            return StatusCode(503, "Could not connect to staff backend.");
        }
    }
}
