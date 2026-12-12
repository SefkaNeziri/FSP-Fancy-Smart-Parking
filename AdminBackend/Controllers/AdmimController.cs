namespace AdminBackend.Controllers;

using ApiGateway.Grpc.Admin;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;
using GrpcStatus = Grpc.Core.StatusCode;

// Admin backend: REST for the admin website, gRPC to the API gateway
[ApiController]
[Route("api")]
public class AdminController : ControllerBase
{
    private readonly AdminService.AdminServiceClient gateway;

    public AdminController(AdminService.AdminServiceClient gateway)
    {
        this.gateway = gateway;
    }

    public record StatusBody(bool IsActive);
    public record PriceBody(string? FacilityName, decimal PricePerHour, string? Currency);
    public record SpotBody(string? FacilityName, string? SpotNumber, string? Status, bool IsAccessible);

    // ---------- Users ----------
    [HttpGet("users")]
    public Task<IActionResult> GetUsers() => Call(async () =>
    {
        UserList reply = await gateway.GetUsersAsync(new Empty());
        return Ok(reply.Users.Select(u => new
        {
            id = u.Id, fullName = u.FullName, email = u.Email, role = u.Role, isActive = u.IsActive
        }));
    });

    [HttpPatch("users/{id:guid}/status")]
    public Task<IActionResult> SetUserStatus(Guid id, [FromBody] StatusBody body) => Call(async () =>
    {
        await gateway.SetUserActiveAsync(new SetUserActiveRequest { Id = id.ToString(), IsActive = body.IsActive });
        return NoContent();
    });

    // ---------- Prices ----------
    [HttpGet("prices")]
    public Task<IActionResult> GetPrices() => Call(async () =>
    {
        PriceList reply = await gateway.GetPricesAsync(new Empty());
        return Ok(reply.Prices.Select(p => new
        {
            id = p.Id, facilityName = p.FacilityName, pricePerHour = (decimal)p.PricePerHour, currency = p.Currency
        }));
    });

    [HttpPost("prices")]
    public IActionResult CreatePrice([FromBody] PriceBody body)
        => BadRequest("New facilities cannot be created here. Edit the price of an existing facility.");

    [HttpPut("prices/{id:guid}")]
    public Task<IActionResult> UpdatePrice(Guid id, [FromBody] PriceBody body) => Call(async () =>
    {
        await gateway.UpdatePriceAsync(new UpdatePriceRequest { Id = id.ToString(), PricePerHour = (double)body.PricePerHour });
        return NoContent();
    });

    [HttpDelete("prices/{id:guid}")]
    public IActionResult DeletePrice(Guid id)
        => BadRequest("Facilities cannot be deleted from the admin site.");

    // ---------- Parking spots ----------
    [HttpGet("parking-spots")]
    public Task<IActionResult> GetSpots() => Call(async () =>
    {
        SpotList reply = await gateway.GetSpotsAsync(new Empty());
        return Ok(reply.Spots.Select(ToJson));
    });

    [HttpPost("parking-spots")]
    public Task<IActionResult> CreateSpot([FromBody] SpotBody body) => Call(async () =>
    {
        Spot created = await gateway.CreateSpotAsync(ToGrpc(body, ""));
        return Created($"/api/parking-spots/{created.Id}", ToJson(created));
    });

    [HttpPut("parking-spots/{id:guid}")]
    public Task<IActionResult> UpdateSpot(Guid id, [FromBody] SpotBody body) => Call(async () =>
    {
        await gateway.UpdateSpotAsync(ToGrpc(body, id.ToString()));
        return NoContent();
    });

    [HttpDelete("parking-spots/{id:guid}")]
    public Task<IActionResult> DeleteSpot(Guid id) => Call(async () =>
    {
        await gateway.DeleteSpotAsync(new IdRequest { Id = id.ToString() });
        return NoContent();
    });

    // ---------- helpers ----------
    private static Spot ToGrpc(SpotBody body, string id) => new()
    {
        Id = id,
        FacilityName = body.FacilityName ?? "",
        SpotNumber = body.SpotNumber ?? "",
        Status = body.Status ?? "Available",
        IsAccessible = body.IsAccessible
    };

    private static object ToJson(Spot s) => new
    {
        id = s.Id, facilityName = s.FacilityName, spotNumber = s.SpotNumber,
        status = s.Status, isAccessible = s.IsAccessible
    };

    // Runs a gRPC call and turns gRPC status codes into HTTP status codes
    private async Task<IActionResult> Call(Func<Task<IActionResult>> action)
    {
        try
        {
            return await action();
        }
        catch (RpcException e)
        {
            Console.WriteLine($"[AdminBackend] gRPC error: {e.StatusCode} {e.Status.Detail}");
            return e.StatusCode switch
            {
                GrpcStatus.NotFound => NotFound(e.Status.Detail),
                GrpcStatus.InvalidArgument => BadRequest(e.Status.Detail),
                GrpcStatus.FailedPrecondition => Conflict(e.Status.Detail),
                GrpcStatus.Unavailable => StatusCode(503, "API gateway is not reachable."),
                _ => StatusCode(500, e.Status.Detail)
            };
        }
    }
}