namespace ApiGateway.Controllers;

using ApiGateway.DTOs;
using ApiGateway.Services;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

[ApiController]
[Route("api")]
public class AdminGatewayController : ControllerBase
{
    private readonly AdminRepository repository;

    public AdminGatewayController(AdminRepository repository)
    {
        this.repository = repository;
    }

    // --- Users ---
    [HttpGet("users")]
    public async Task<ActionResult<IEnumerable<UserAccountDto>>> GetUsers()
    {
        return Ok(await repository.GetUsersAsync());
    }

    [HttpPatch("users/{id:guid}/status")]
    public async Task<ActionResult> SetUserStatus(Guid id, [FromBody] UserStatusDto status)
    {
        bool updated = await repository.SetUserActiveAsync(id, status.IsActive);
        return updated ? NoContent() : NotFound();
    }

    // --- Prices ---
    [HttpGet("prices")]
    public async Task<ActionResult<IEnumerable<ParkingPriceDto>>> GetPrices()
    {
        return Ok(await repository.GetPricesAsync());
    }

    [HttpPost("prices")]
    public ActionResult CreatePrice([FromBody] ParkingPriceDto price)
    {
        return BadRequest("New facilities cannot be created here. Edit the price of an existing facility.");
    }

    [HttpPut("prices/{id:guid}")]
    public async Task<ActionResult> UpdatePrice(Guid id, [FromBody] ParkingPriceDto updated)
    {
        bool ok = await repository.UpdatePriceAsync(id, updated.PricePerHour);
        return ok ? NoContent() : NotFound();
    }

    [HttpDelete("prices/{id:guid}")]
    public ActionResult DeletePrice(Guid id)
    {
        return BadRequest("Facilities cannot be deleted from the admin site.");
    }

    // --- Parking spots ---
    [HttpGet("parking-spots")]
    public async Task<ActionResult<IEnumerable<AdminParkingSpotDto>>> GetSpots()
    {
        return Ok(await repository.GetSpotsAsync());
    }

    [HttpPost("parking-spots")]
    public async Task<ActionResult> CreateSpot([FromBody] AdminParkingSpotDto spot)
    {
        Guid? id = await repository.CreateSpotAsync(spot);
        if (id == null) return BadRequest($"Facility '{spot.FacilityName}' does not exist.");
        spot.Id = id.Value;
        return Created($"/api/parking-spots/{spot.Id}", spot);
    }

    [HttpPut("parking-spots/{id:guid}")]
    public async Task<ActionResult> UpdateSpot(Guid id, [FromBody] AdminParkingSpotDto updated)
    {
        bool ok = await repository.UpdateSpotAsync(id, updated);
        return ok ? NoContent() : NotFound();
    }

    [HttpDelete("parking-spots/{id:guid}")]
    public async Task<ActionResult> DeleteSpot(Guid id)
    {
        try
        {
            bool ok = await repository.DeleteSpotAsync(id);
            return ok ? NoContent() : NotFound();
        }
        catch (PostgresException e) when (e.SqlState == "23503")
        {
            // foreign key: the spot still has reservations or reports
            return Conflict("Spot is used by reservations or reports. Set it to Unavailable instead.");
        }
    }
}