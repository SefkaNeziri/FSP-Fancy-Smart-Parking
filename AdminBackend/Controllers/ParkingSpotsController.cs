using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Data.Grpc;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Use case 12: add and manage parking spots.</summary>
[ApiController]
[Route("api/parking-spots")]
public class ParkingSpotsController(
    SpotData.SpotDataClient spots,
    FacilityData.FacilityDataClient facilities) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<ParkingSpotDto>> GetSpots()
    {
        SpotList list = await spots.ListSpotsAsync(new ListSpotsRequest());
        return list.Spots.Select(ToDto);
    }

    [HttpPost]
    public async Task<ActionResult<ParkingSpotDto>> CreateSpot([FromBody] ParkingSpotDto spot)
    {
        if (string.IsNullOrWhiteSpace(spot.SpotNumber))
        {
            return BadRequest(new { error = "Spot number is required" });
        }

        FacilityMessage facility = await facilities.GetFacilityByNameAsync(spot.FacilityName);
        SpotMessage created = await spots.CreateSpotAsync(new SpotMessage
        {
            FacilityId = facility.Id,
            SpotNumber = spot.SpotNumber.Trim(),
            CurrentStatus = AdminMapping.SpotStatusValue(spot.Status),
            IsAccessible = spot.IsAccessible
        });
        return CreatedAtAction(nameof(GetSpots), ToDto(created));
    }

    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdateSpot(Guid id, [FromBody] ParkingSpotDto spot)
    {
        if (string.IsNullOrWhiteSpace(spot.SpotNumber))
        {
            return BadRequest(new { error = "Spot number is required" });
        }

        FacilityMessage facility = await facilities.GetFacilityByNameAsync(spot.FacilityName);
        await spots.UpdateSpotAsync(new SpotMessage
        {
            Id = id.ToString(),
            FacilityId = facility.Id,
            SpotNumber = spot.SpotNumber.Trim(),
            CurrentStatus = AdminMapping.SpotStatusValue(spot.Status),
            IsAccessible = spot.IsAccessible
        });
        return NoContent();
    }

    /// <summary>A spot that already has reservations cannot be deleted (HTTP 409).</summary>
    [HttpDelete("{id:guid}")]
    public async Task<IActionResult> DeleteSpot(Guid id)
    {
        await spots.DeleteSpotAsync(new IdRequest { Id = id.ToString() });
        return NoContent();
    }

    private static ParkingSpotDto ToDto(SpotMessage s) => new()
    {
        Id = Guid.Parse(s.Id),
        FacilityName = s.FacilityName,
        SpotNumber = s.SpotNumber,
        Status = AdminMapping.SpotStatusLabel(s.CurrentStatus),
        IsAccessible = s.IsAccessible
    };
}
