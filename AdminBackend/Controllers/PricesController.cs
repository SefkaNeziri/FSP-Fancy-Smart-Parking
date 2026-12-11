using AdminBackend.Data;
using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Admin.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>
/// Use case 11: manage parking prices.
/// Every parking facility has one hourly price, always in DKK.
/// </summary>
[ApiController]
[Route("api/prices")]
public class PricesController(ParkingAdmin.ParkingAdminClient parking, AuditLogRepository audit) : ControllerBase
{
    private const string Currency = "DKK";

    [HttpGet]
    public async Task<IEnumerable<ParkingPriceDto>> GetPrices()
    {
        AdminFacilityList list = await parking.ListFacilitiesAsync(new Empty());
        return list.Facilities.Select(ToDto);
    }

    /// <summary>Sets the price of an existing facility, found by its name.</summary>
    [HttpPost]
    public async Task<ActionResult<ParkingPriceDto>> CreatePrice([FromBody] ParkingPriceDto price)
    {
        if (ValidatePrice(price) is { } problem)
        {
            return problem;
        }

        AdminFacility saved = await parking.SetFacilityPriceAsync(new AdminSetPriceRequest
        {
            FacilityName = price.FacilityName,
            HourlyRate = AdminMapping.Money(price.PricePerHour)
        });
        await audit.AddAsync("PRICE_CHANGED", $"{saved.Name}: {saved.HourlyRate} DKK/h");
        return CreatedAtAction(nameof(GetPrices), ToDto(saved));
    }

    /// <summary>Changes the facility name and/or price (the id is the facility id).</summary>
    [HttpPut("{id:guid}")]
    public async Task<IActionResult> UpdatePrice(Guid id, [FromBody] ParkingPriceDto price)
    {
        if (ValidatePrice(price) is { } problem)
        {
            return problem;
        }

        AdminFacility saved = await parking.UpdateFacilityAsync(new AdminFacility
        {
            Id = id.ToString(),
            Name = price.FacilityName,
            HourlyRate = AdminMapping.Money(price.PricePerHour)
        });
        await audit.AddAsync("PRICE_CHANGED", $"{saved.Name}: {saved.HourlyRate} DKK/h");
        return NoContent();
    }

    /// <summary>A facility cannot exist without a price, so a price cannot be deleted on its own.</summary>
    [HttpDelete("{id:guid}")]
    public IActionResult DeletePrice(Guid id) =>
        Conflict(new { error = "Every facility must have a price. Change the price instead of deleting it." });

    private ActionResult? ValidatePrice(ParkingPriceDto price)
    {
        if (string.IsNullOrWhiteSpace(price.FacilityName))
        {
            return BadRequest(new { error = "Facility name is required" });
        }
        if (price.PricePerHour < 0)
        {
            return BadRequest(new { error = "Price cannot be negative" });
        }
        if (!string.Equals(price.Currency, Currency, StringComparison.OrdinalIgnoreCase))
        {
            return BadRequest(new { error = "Only DKK is supported" });
        }
        return null;
    }

    private static ParkingPriceDto ToDto(AdminFacility f) => new()
    {
        Id = Guid.Parse(f.Id),
        FacilityName = f.Name,
        PricePerHour = AdminMapping.Money(f.HourlyRate),
        Currency = Currency
    };
}
