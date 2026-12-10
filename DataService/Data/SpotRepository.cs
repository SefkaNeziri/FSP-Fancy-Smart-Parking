using Npgsql;

namespace DataService.Data;

/// <summary>Table "parking_spots". Reads also return the facility name (useful for the admin list).</summary>
public sealed class SpotRepository(NpgsqlDataSource db)
{
    private const string Select =
        """
        SELECT s.id, s.facility_id, s.spot_number, s.current_status::text, s.is_accessible, f.name
        FROM parking_spots s
        JOIN parking_facilities f ON f.id = s.facility_id
        """;

    // Optional filters: a null facility or an empty status means "all".
    private const string Filter =
        "WHERE (@facility IS NULL OR s.facility_id = @facility) AND (@status = '' OR s.current_status::text = @status)";

    public async Task<Spot> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"{Select} WHERE s.id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Spot not found");
    }

    /// <summary>Spot numbers like "A1" can repeat across facilities; the first match is returned.</summary>
    public async Task<Spot> FindByNumberAsync(string spotNumber)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"{Select} WHERE upper(s.spot_number) = upper(@number) ORDER BY f.name LIMIT 1");
        cmd.AddValue("number", spotNumber.Trim());
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Spot not found");
    }

    public async Task<List<Spot>> ListAsync(Guid? facilityId, string status)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"{Select} {Filter} ORDER BY f.name, s.spot_number");
        cmd.AddUuid("facility", facilityId);
        cmd.AddValue("status", status);
        return await cmd.ReadAllAsync(Map);
    }

    public async Task<long> CountAsync(Guid? facilityId, string status)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT count(*) FROM parking_spots s {Filter}");
        cmd.AddUuid("facility", facilityId);
        cmd.AddValue("status", status);
        return (long)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<Spot> CreateAsync(Spot spot)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            """
            INSERT INTO parking_spots (facility_id, spot_number, current_status, is_accessible)
            VALUES (@facility, @number, @status, @accessible)
            RETURNING id
            """);
        cmd.AddValue("facility", spot.FacilityId);
        cmd.AddValue("number", spot.SpotNumber);
        cmd.AddEnum("status", spot.CurrentStatus);
        cmd.AddValue("accessible", spot.IsAccessible);
        var id = (Guid)(await cmd.ExecuteScalarAsync())!;
        return await GetByIdAsync(id);
    }

    public async Task<Spot> UpdateAsync(Spot spot)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            """
            UPDATE parking_spots
            SET facility_id = @facility, spot_number = @number, current_status = @status, is_accessible = @accessible
            WHERE id = @id
            """);
        cmd.AddValue("id", spot.Id);
        cmd.AddValue("facility", spot.FacilityId);
        cmd.AddValue("number", spot.SpotNumber);
        cmd.AddEnum("status", spot.CurrentStatus);
        cmd.AddValue("accessible", spot.IsAccessible);
        if (await cmd.ExecuteNonQueryAsync() == 0)
        {
            throw new NotFoundException("Spot not found");
        }
        return await GetByIdAsync(spot.Id);
    }

    /// <summary>Fails with a foreign key error (sent as FAILED_PRECONDITION) if the spot has reservations.</summary>
    public async Task DeleteAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand("DELETE FROM parking_spots WHERE id = @id");
        cmd.AddValue("id", id);
        if (await cmd.ExecuteNonQueryAsync() == 0)
        {
            throw new NotFoundException("Spot not found");
        }
    }

    private static Spot Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetString(2),
        r.GetString(3),
        r.GetBoolean(4),
        r.GetNullableString(5));
}
