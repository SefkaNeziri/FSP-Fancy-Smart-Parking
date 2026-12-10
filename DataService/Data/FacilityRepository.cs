using Npgsql;

namespace DataService.Data;

/// <summary>Table "parking_facilities" (a parking lot with its hourly price).</summary>
public sealed class FacilityRepository(NpgsqlDataSource db)
{
    private const string Columns = "id, name, address, latitude, longitude, hourly_rate, created_at";

    public async Task<List<Facility>> ListAllAsync()
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM parking_facilities ORDER BY name");
        return await cmd.ReadAllAsync(Map);
    }

    public async Task<Facility> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM parking_facilities WHERE id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Facility not found");
    }

    public async Task<Facility> CreateAsync(Facility facility)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             INSERT INTO parking_facilities (name, address, latitude, longitude, hourly_rate)
             VALUES (@name, @address, @lat, @lng, @rate)
             RETURNING {Columns}
             """);
        AddFields(cmd, facility);
        return (await cmd.ReadFirstOrDefaultAsync(Map))!;
    }

    public async Task<Facility> UpdateAsync(Facility facility)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             UPDATE parking_facilities
             SET name = @name, address = @address, latitude = @lat, longitude = @lng, hourly_rate = @rate
             WHERE id = @id
             RETURNING {Columns}
             """);
        cmd.AddValue("id", facility.Id);
        AddFields(cmd, facility);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Facility not found");
    }

    private static void AddFields(NpgsqlCommand cmd, Facility facility)
    {
        cmd.AddValue("name", facility.Name);
        cmd.AddValue("address", facility.Address);
        cmd.AddValue("lat", facility.Latitude);
        cmd.AddValue("lng", facility.Longitude);
        cmd.AddValue("rate", facility.HourlyRate);
    }

    private static Facility Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetString(1),
        r.GetString(2),
        r.GetDouble(3),
        r.GetDouble(4),
        r.GetDecimal(5),
        r.GetDateTime(6));
}
