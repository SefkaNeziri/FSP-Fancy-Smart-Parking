using Npgsql;

namespace DataService.Data;

/// <summary>Table "illegal_parking_reports" (written by parking staff).</summary>
public sealed class IllegalParkingRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, spot_id, vehicle_id, country_code, license_plate, note, created_at";

    /// <summary>Saves the report and marks the spot OCCUPIED in one transaction.</summary>
    public async Task<IllegalParkingReport> CreateAsync(IllegalParkingReport report)
    {
        await using NpgsqlConnection connection = await db.OpenConnectionAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        IllegalParkingReport saved;
        await using (var insert = new NpgsqlCommand(
            $"""
             INSERT INTO illegal_parking_reports (spot_id, vehicle_id, country_code, license_plate, note)
             VALUES (@spot, @vehicle, @country, @plate, @note)
             RETURNING {Columns}
             """, connection, transaction))
        {
            insert.AddValue("spot", report.SpotId);
            insert.AddUuid("vehicle", report.VehicleId);
            insert.AddValue("country", report.CountryCode);
            insert.AddValue("plate", report.LicensePlate);
            insert.AddValue("note", report.Note);
            saved = (await insert.ReadFirstOrDefaultAsync(Map))!;
        }

        await using (var occupy = new NpgsqlCommand(
            "UPDATE parking_spots SET current_status = 'OCCUPIED' WHERE id = @spot", connection, transaction))
        {
            occupy.AddValue("spot", report.SpotId);
            await occupy.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return saved;
    }

    private static IllegalParkingReport Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetNullableGuid(2),
        r.GetString(3),
        r.GetString(4),
        r.GetNullableString(5),
        r.GetDateTime(6));
}
