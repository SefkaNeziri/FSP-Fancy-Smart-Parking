using AdminBackend.Data;
using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Admin.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Parking facilities (needed before spots and prices can be added to them).</summary>
[ApiController]
[Route("api/facilities")]
public class FacilitiesController(ParkingAdmin.ParkingAdminClient parking, AuditLogRepository audit) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<FacilityDto>> GetFacilities()
    {
        AdminFacilityList list = await parking.ListFacilitiesAsync(new Empty());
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

        AdminFacility created = await parking.CreateFacilityAsync(new AdminFacility
        {
            Name = facility.Name,
            Address = facility.Address,
            Latitude = facility.Latitude,
            Longitude = facility.Longitude,
            HourlyRate = AdminMapping.Money(facility.PricePerHour)
        });
        await audit.AddAsync("FACILITY_CREATED", $"{created.Name} ({created.HourlyRate} DKK/h)");
        return CreatedAtAction(nameof(GetFacilities), ToDto(created));
    }

    private static FacilityDto ToDto(AdminFacility f) => new()
    {
        Id = Guid.Parse(f.Id),
        Name = f.Name,
        Address = f.Address,
        Latitude = f.Latitude,
        Longitude = f.Longitude,
        PricePerHour = AdminMapping.Money(f.HourlyRate)
    };
}
