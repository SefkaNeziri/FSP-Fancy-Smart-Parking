using Npgsql;

namespace DataService.Data;

/// <summary>Table "notifications" (messages shown to the driver).</summary>
public sealed class NotificationRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, driver_id, reservation_id, title, message, type::text, is_read, created_at";

    public async Task<Notification> CreateAsync(Notification notification)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             INSERT INTO notifications (driver_id, reservation_id, title, message, type)
             VALUES (@driver, @reservation, @title, @message, @type)
             RETURNING {Columns}
             """);
        cmd.AddValue("driver", notification.DriverId);
        cmd.AddUuid("reservation", notification.ReservationId);
        cmd.AddValue("title", notification.Title);
        cmd.AddValue("message", notification.Message);
        cmd.AddEnum("type", notification.Type);
        return (await cmd.ReadFirstOrDefaultAsync(Map))!;
    }

    public async Task<List<Notification>> ListByDriverAsync(Guid driverId)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"SELECT {Columns} FROM notifications WHERE driver_id = @driver ORDER BY created_at DESC");
        cmd.AddValue("driver", driverId);
        return await cmd.ReadAllAsync(Map);
    }

    public async Task<bool> ExistsAsync(Guid reservationId, string type)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            "SELECT EXISTS (SELECT 1 FROM notifications WHERE reservation_id = @reservation AND type::text = @type)");
        cmd.AddValue("reservation", reservationId);
        cmd.AddValue("type", type);
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    private static Notification Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetNullableGuid(2),
        r.GetString(3),
        r.GetString(4),
        r.GetString(5),
        r.GetBoolOrFalse(6),
        r.GetDateTime(7));
}
