using System.Net.Http.Json;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc;

namespace ApiGateway.Services;

/// <summary>
/// Sends requests from the gateway to the Java backends (server-to-server communication).
/// The answer of the backend - status code, error message and data - is passed on unchanged,
/// so the apps get the same result as if they had called the backend directly.
/// </summary>
public sealed class BackendClient(HttpClient http, IConfiguration config, ILogger<BackendClient> logger)
{
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public string DriverService => config["Backends:DriverService"] ?? "http://localhost:9091";

    public string StaffService => config["Backends:StaffService"] ?? "http://localhost:9090";

    /// <summary>Forwards a request and returns the backend's answer as it is.</summary>
    public async Task<IActionResult> ForwardAsync(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(method, url, body);
            string content = await response.Content.ReadAsStringAsync();

            if (string.IsNullOrEmpty(content))
            {
                return new StatusCodeResult((int)response.StatusCode);
            }

            return new ContentResult
            {
                StatusCode = (int)response.StatusCode,
                Content = content,
                ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json"
            };
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return Unavailable(url, e);
        }
    }

    /// <summary>
    /// For requests where the gateway needs the data itself (to convert it for the admin website).
    /// Returns either the data or the error answer of the backend.
    /// </summary>
    public async Task<(T? Value, IActionResult? Error)> GetDataAsync<T>(HttpMethod method, string url, object? body = null)
    {
        try
        {
            using HttpResponseMessage response = await SendAsync(method, url, body);
            string content = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                return (default, new ContentResult
                {
                    StatusCode = (int)response.StatusCode,
                    Content = content,
                    ContentType = response.Content.Headers.ContentType?.ToString() ?? "application/json"
                });
            }

            T? value = string.IsNullOrEmpty(content) ? default : JsonSerializer.Deserialize<T>(content, Json);
            return (value, null);
        }
        catch (Exception e) when (e is HttpRequestException or TaskCanceledException)
        {
            return (default, Unavailable(url, e));
        }
    }

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string url, object? body)
    {
        var request = new HttpRequestMessage(method, url);
        if (body is not null)
        {
            request.Content = JsonContent.Create(body, options: Json);
        }
        return await http.SendAsync(request);
    }

    /// <summary>503 with a readable message when a backend is not running (NFR4).</summary>
    private ObjectResult Unavailable(string url, Exception e)
    {
        logger.LogWarning("Backend not reachable: {Url} ({Message})", url, e.Message);
        string service = url.StartsWith(StaffService) ? "staff service" : "driver service";
        return new ObjectResult(new
        {
            status = 503,
            error = "Service Unavailable",
            message = $"The {service} is not reachable. Please try again later."
        })
        { StatusCode = StatusCodes.Status503ServiceUnavailable };
    }
}
