
namespace ApiGateway.Services;

using ApiGateway.DTOs;
using Npgsql;

// Admin data access: the gateway talks to PostgreSQL directly for admin use cases
public class AdminRepository
{
    private readonly string connectionString;

    public AdminRepository(IConfiguration config)
    {
        connectionString = config.GetConnectionString("FspDb")
            ?? throw new InvalidOperationException("Missing ConnectionStrings:FspDb");
    }

    private async Task<NpgsqlConnection> OpenAsync()
    {
        var conn = new NpgsqlConnection(connectionString);
        await conn.OpenAsync();
        return conn;
    }

    // ---------- Users ----------
    public async Task<List<UserAccountDto>> GetUsersAsync()
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            @"SELECT id, COALESCE(first_name,'') || ' ' || COALESCE(last_name,''), email, role, is_active
              FROM users ORDER BY email", conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var result = new List<UserAccountDto>();
        while (await reader.ReadAsync())
        {
            result.Add(new UserAccountDto
            {
                Id = reader.GetGuid(0),
                FullName = reader.GetString(1).Trim(),
                Email = reader.GetString(2),
                Role = reader.GetString(3),
                IsActive = reader.GetBoolean(4)
            });
        }
        return result;
    }

    public async Task<bool> SetUserActiveAsync(Guid id, bool active)
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "UPDATE users SET is_active = @active WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("active", active);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // ---------- Prices (hourly_rate of a facility) ----------
    public async Task<List<ParkingPriceDto>> GetPricesAsync()
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id, name, hourly_rate FROM parking_facilities ORDER BY name", conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var result = new List<ParkingPriceDto>();
        while (await reader.ReadAsync())
        {
            result.Add(new ParkingPriceDto
            {
                Id = reader.GetGuid(0),
                FacilityName = reader.GetString(1),
                PricePerHour = reader.GetDecimal(2),
                Currency = "DKK"
            });
        }
        return result;
    }

    public async Task<bool> UpdatePriceAsync(Guid facilityId, decimal pricePerHour)
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            "UPDATE parking_facilities SET hourly_rate = @rate WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("rate", pricePerHour);
        cmd.Parameters.AddWithValue("id", facilityId);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // ---------- Parking spots ----------
    public async Task<List<AdminParkingSpotDto>> GetSpotsAsync()
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            @"SELECT ps.id, pf.name, ps.spot_number, ps.current_status::text, ps.is_accessible
              FROM parking_spots ps JOIN parking_facilities pf ON pf.id = ps.facility_id
              ORDER BY pf.name, ps.spot_number", conn);
        await using var reader = await cmd.ExecuteReaderAsync();

        var result = new List<AdminParkingSpotDto>();
        while (await reader.ReadAsync())
        {
            result.Add(new AdminParkingSpotDto
            {
                Id = reader.GetGuid(0),
                FacilityName = reader.GetString(1),
                SpotNumber = reader.GetString(2),
                Status = StatusFromDb(reader.GetString(3)),
                IsAccessible = reader.GetBoolean(4)
            });
        }
        return result;
    }

    public async Task<Guid?> CreateSpotAsync(AdminParkingSpotDto spot)
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            @"INSERT INTO parking_spots (facility_id, spot_number, current_status, is_accessible)
              SELECT id, @number, @status::spot_status, @accessible
              FROM parking_facilities WHERE name = @facility
              RETURNING id", conn);
        cmd.Parameters.AddWithValue("number", spot.SpotNumber);
        cmd.Parameters.AddWithValue("status", StatusToDb(spot.Status));
        cmd.Parameters.AddWithValue("accessible", spot.IsAccessible);
        cmd.Parameters.AddWithValue("facility", spot.FacilityName);
        object? id = await cmd.ExecuteScalarAsync();
        return id as Guid?;
    }

    public async Task<bool> UpdateSpotAsync(Guid id, AdminParkingSpotDto spot)
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand(
            @"UPDATE parking_spots
              SET spot_number = @number, current_status = @status::spot_status, is_accessible = @accessible
              WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("number", spot.SpotNumber);
        cmd.Parameters.AddWithValue("status", StatusToDb(spot.Status));
        cmd.Parameters.AddWithValue("accessible", spot.IsAccessible);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    public async Task<bool> DeleteSpotAsync(Guid id)
    {
        await using var conn = await OpenAsync();
        await using var cmd = new NpgsqlCommand("DELETE FROM parking_spots WHERE id = @id", conn);
        cmd.Parameters.AddWithValue("id", id);
        return await cmd.ExecuteNonQueryAsync() > 0;
    }

    // Admin site uses "Available/Booked/In Use/Unavailable", the database uses the spot_status enum
    private static string StatusToDb(string status) => status switch
    {
        "Booked" => "RESERVED",
        "In Use" => "OCCUPIED",
        "Unavailable" => "UNAVAILABLE",
        _ => "AVAILABLE"
    };

    private static string StatusFromDb(string status) => status switch
    {
        "RESERVED" => "Booked",
        "OCCUPIED" => "In Use",
        "UNAVAILABLE" => "Unavailable",
        _ => "Available"
    };
}