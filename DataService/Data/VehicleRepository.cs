using Npgsql;

namespace DataService.Data;

/// <summary>Table "vehicles".</summary>
public sealed class VehicleRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, driver_id, license_plate, country_code, brand, model, is_default, created_at";

    public async Task<Vehicle> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM vehicles WHERE id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Vehicle not found");
    }

    public async Task<List<Vehicle>> ListByDriverAsync(Guid driverId)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"SELECT {Columns} FROM vehicles WHERE driver_id = @driver ORDER BY is_default DESC, created_at");
        cmd.AddValue("driver", driverId);
        return await cmd.ReadAllAsync(Map);
    }

    public async Task<Vehicle> CreateAsync(Vehicle vehicle)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             INSERT INTO vehicles (driver_id, license_plate, country_code, brand, model, is_default)
             VALUES (@driver, @plate, @country, @brand, @model, @default)
             RETURNING {Columns}
             """);
        cmd.AddValue("driver", vehicle.DriverId);
        cmd.AddValue("plate", vehicle.LicensePlate);
        cmd.AddValue("country", vehicle.CountryCode);
        cmd.AddValue("brand", vehicle.Brand);
        cmd.AddValue("model", vehicle.Model);
        cmd.AddValue("default", vehicle.IsDefault);
        return (await cmd.ReadFirstOrDefaultAsync(Map))!;
    }

    /// <summary>
    /// Finds a car by its plate, ignoring spaces and letter case. When the country code is empty,
    /// any country matches.
    /// </summary>
    public async Task<Vehicle> FindByPlateAsync(string countryCode, string licensePlate)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             SELECT {Columns} FROM vehicles
             WHERE upper(replace(license_plate, ' ', '')) = upper(replace(@plate, ' ', ''))
               AND (@country = '' OR upper(coalesce(country_code, '')) = upper(@country))
             ORDER BY created_at
             LIMIT 1
             """);
        cmd.AddValue("plate", licensePlate);
        cmd.AddValue("country", countryCode);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Vehicle not found");
    }

    private static Vehicle Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetString(2),
        r.GetNullableString(3),
        r.GetNullableString(4),
        r.GetNullableString(5),
        r.GetBoolOrFalse(6),
        r.GetDateTime(7));
}
