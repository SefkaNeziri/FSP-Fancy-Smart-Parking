namespace AdminBackend.Controllers;

using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

// Admin backend: the admin website calls this, and this calls the API gateway (server-to-server)
[ApiController]
[Route("api")]
public class AdminController : ControllerBase
{
    private readonly HttpClient gateway;

    public AdminController(IHttpClientFactory factory)
    {
        gateway = factory.CreateClient("Gateway");
    }

    [HttpGet("users")]
    public Task<IActionResult> GetUsers() => Forward(HttpMethod.Get, "api/users");

    [HttpPatch("users/{id:guid}/status")]
    public Task<IActionResult> SetUserStatus(Guid id, [FromBody] JsonElement body)
        => Forward(HttpMethod.Patch, $"api/users/{id}/status", body);

    [HttpGet("prices")]
    public Task<IActionResult> GetPrices() => Forward(HttpMethod.Get, "api/prices");

    [HttpPost("prices")]
    public Task<IActionResult> CreatePrice([FromBody] JsonElement body)
        => Forward(HttpMethod.Post, "api/prices", body);

    [HttpPut("prices/{id:guid}")]
    public Task<IActionResult> UpdatePrice(Guid id, [FromBody] JsonElement body)
        => Forward(HttpMethod.Put, $"api/prices/{id}", body);

    [HttpDelete("prices/{id:guid}")]
    public Task<IActionResult> DeletePrice(Guid id) => Forward(HttpMethod.Delete, $"api/prices/{id}");

    [HttpGet("parking-spots")]
    public Task<IActionResult> GetSpots() => Forward(HttpMethod.Get, "api/parking-spots");

    [HttpPost("parking-spots")]
    public Task<IActionResult> CreateSpot([FromBody] JsonElement body)
        => Forward(HttpMethod.Post, "api/parking-spots", body);

    [HttpPut("parking-spots/{id:guid}")]
    public Task<IActionResult> UpdateSpot(Guid id, [FromBody] JsonElement body)
        => Forward(HttpMethod.Put, $"api/parking-spots/{id}", body);

    [HttpDelete("parking-spots/{id:guid}")]
    public Task<IActionResult> DeleteSpot(Guid id) => Forward(HttpMethod.Delete, $"api/parking-spots/{id}");

    // Sends the request to the gateway and returns the gateway's status code and body
    private async Task<IActionResult> Forward(HttpMethod method, string path, JsonElement? body = null)
    {
        try
        {
            var request = new HttpRequestMessage(method, path);
            if (body != null) request.Content = JsonContent.Create(body.Value);

            HttpResponseMessage response = await gateway.SendAsync(request);
            string content = await response.Content.ReadAsStringAsync();
            Console.WriteLine($"[AdminBackend] {method} {path} -> {(int)response.StatusCode}");

            return new ContentResult
            {
                StatusCode = (int)response.StatusCode,
                Content = content,
                ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json"
            };
        }
        catch (HttpRequestException e)
        {
            Console.WriteLine($"[AdminBackend] Gateway unreachable: {e.Message}");
            return StatusCode(503, "API gateway is not reachable.");
        }
    }
}