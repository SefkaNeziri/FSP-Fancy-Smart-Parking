using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Parking facilities (needed before spots and prices can be added to them).</summary>
[ApiController]
[Route("api/facilities")]
public class FacilitiesController(FacilityData.FacilityDataClient facilities) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<FacilityDto>> GetFacilities()
    {
        FacilityList list = await facilities.ListFacilitiesAsync(new Empty());
        return list.Facilities.Select(ToDto);
    }

    [HttpPost]
    public async Task<ActionResult<FacilityDto>> CreateFacility([FromBody] FacilityDto facility)
    {
        if (string.IsNullOrWhiteSpace(facility.Name) || string.IsNullOrWhiteSpace(facility.Address))
        {
            return BadRequest(new { error = "Name and address are required" });
        }
        if (facility.PricePerHour < 0)
        {
            return BadRequest(new { error = "Price cannot be negative" });
        }
        if (await facilities.FindFacilityByNameAsync(facility.Name) is not null)
        {
            return Conflict(new { error = $"Facility '{facility.Name}' already exists" });
        }

        FacilityMessage created = await facilities.CreateFacilityAsync(new FacilityMessage
        {
            Name = facility.Name.Trim(),
            Address = facility.Address.Trim(),
            Latitude = facility.Latitude,
            Longitude = facility.Longitude,
            HourlyRate = AdminMapping.Money(facility.PricePerHour)
        });
        return CreatedAtAction(nameof(GetFacilities), ToDto(created));
    }

    private static FacilityDto ToDto(FacilityMessage f) => new()
    {
        Id = Guid.Parse(f.Id),
        Name = f.Name,
        Address = f.Address,
        Latitude = f.Latitude,
        Longitude = f.Longitude,
        PricePerHour = AdminMapping.Money(f.HourlyRate)
    };
}
