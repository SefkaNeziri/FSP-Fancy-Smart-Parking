using AdminBackend.Data;
using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Admin.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Use case 12: add and manage parking spots (through the Parking application server).</summary>
[ApiController]
[Route("api/parking-spots")]
public class ParkingSpotsController(ParkingAdmin.ParkingAdminClient parking, AuditLogRepository audit) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ParkingSpotDto>> GetSpots()
    {
        AdminSpotList list = await parking.ListSpotsAsync(new Empty());
        return list.Spots.Select(ToDto);
    }

    [HttpPost]
    public async Task<ActionResult<ParkingSpotDto>> CreateSpot([FromBody] ParkingSpotDto spot)
    {
        if (string.IsNullOrWhiteSpace(spot.SpotNumber))
        {
            return BadRequest(new { error = "Spot number is required" });
        }

        AdminSpot created = await parking.CreateSpotAsync(ToMessage(spot));
        await audit.AddAsync("SPOT_CREATED", $"{created.FacilityName} {created.SpotNumber}");
        return CreatedAtAction(nameof(GetSpots), ToDto(created));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSpot(Guid id, [FromBody] ParkingSpotDto spot)
    {
        if (string.IsNullOrWhiteSpace(spot.SpotNumber))
        {
            return BadRequest(new { error = "Spot number is required" });
        }

        AdminSpot message = ToMessage(spot);
        message.Id = id.ToString();
        AdminSpot saved = await parking.UpdateSpotAsync(message);
        await audit.AddAsync("SPOT_UPDATED", $"{saved.FacilityName} {saved.SpotNumber} -> {saved.Status}");
        return NoContent();
    }

    /// <summary>A spot that already has reservations cannot be deleted (HTTP 409).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSpot(Guid id)
    {
        await parking.DeleteSpotAsync(new AdminIdRequest { Id = id.ToString() });
        await audit.AddAsync("SPOT_DELETED", id.ToString());
        return NoContent();
    }

    private static AdminSpot ToMessage(ParkingSpotDto spot) => new()
    {
        FacilityName = spot.FacilityName ?? "",
        SpotNumber = spot.SpotNumber.Trim(),
        Status = AdminMapping.SpotStatusValue(spot.Status),
        IsAccessible = spot.IsAccessible
    };

    private static ParkingSpotDto ToDto(AdminSpot s) => new()
    {
        Id = Guid.Parse(s.Id),
        FacilityName = s.FacilityName,
        SpotNumber = s.SpotNumber,
        Status = AdminMapping.SpotStatusLabel(s.Status),
        IsAccessible = s.IsAccessible
    };
}
