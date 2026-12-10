using Npgsql;

namespace DataService.Data;

/// <summary>
/// Table "reservations". Creating and cancelling also change the parking spot (and payments),
/// so those operations run in one database transaction: either everything is saved or nothing.
/// </summary>
public sealed class ReservationRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, driver_id, spot_id, vehicle_id, start_time, end_time, total_price, status::text, created_at";

    public async Task<Reservation> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM reservations WHERE id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Reservation not found");
    }

    /// <summary>Optional filters: a null driver or an empty status list means "all".</summary>
    public async Task<List<Reservation>> ListAsync(Guid? driverId, IReadOnlyCollection<string> statuses)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             SELECT {Columns} FROM reservations
             WHERE (@driver IS NULL OR driver_id = @driver)
               AND (cardinality(@statuses) = 0 OR status::text = ANY(@statuses))
             ORDER BY start_time DESC
             """);
        cmd.AddUuid("driver", driverId);
        cmd.AddValue("statuses", statuses.ToArray());
        return await cmd.ReadAllAsync(Map);
    }

    /// <summary>The confirmed reservation that covers "now" on the given spot (used by the staff app).</summary>
    public async Task<Reservation> FindActiveForSpotAsync(Guid spotId)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"""
             SELECT {Columns} FROM reservations
             WHERE spot_id = @spot
               AND status::text IN ('CONFIRMED', 'ACTIVE')
               AND now() BETWEEN start_time AND end_time
             ORDER BY start_time DESC
             LIMIT 1
             """);
        cmd.AddValue("spot", spotId);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("No active reservation on this spot");
    }

    /// <summary>
    /// Locks the spot and creates the reservation in one transaction.
    /// The UPDATE only succeeds while the spot is still AVAILABLE, so two drivers can never
    /// reserve the same spot at the same time (non-functional requirement NFR5).
    /// </summary>
    public async Task<Reservation> CreateAsync(Reservation reservation)
    {
        await using NpgsqlConnection connection = await db.OpenConnectionAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        await using (var lockSpot = new NpgsqlCommand(
            "UPDATE parking_spots SET current_status = 'RESERVED' WHERE id = @spot AND current_status = 'AVAILABLE'",
            connection, transaction))
        {
            lockSpot.AddValue("spot", reservation.SpotId);
            if (await lockSpot.ExecuteNonQueryAsync() == 0)
            {
                await using var exists = new NpgsqlCommand(
                    "SELECT EXISTS (SELECT 1 FROM parking_spots WHERE id = @spot)", connection, transaction);
                exists.AddValue("spot", reservation.SpotId);
                bool spotExists = (bool)(await exists.ExecuteScalarAsync())!;
                if (spotExists)
                {
                    throw new ConflictException("Spot is not available");
                }
                throw new NotFoundException("Spot not found");
            }
        }

        Reservation created;
        await using (var insert = new NpgsqlCommand(
            $"""
             INSERT INTO reservations (driver_id, spot_id, vehicle_id, start_time, end_time, total_price, status)
             VALUES (@driver, @spot, @vehicle, @start, @end, @price, @status)
             RETURNING {Columns}
             """, connection, transaction))
        {
            insert.AddValue("driver", reservation.DriverId);
            insert.AddValue("spot", reservation.SpotId);
            insert.AddUuid("vehicle", reservation.VehicleId);
            insert.AddValue("start", reservation.StartTime);
            insert.AddValue("end", reservation.EndTime);
            insert.AddValue("price", reservation.TotalPrice);
            insert.AddEnum("status", string.IsNullOrEmpty(reservation.Status) ? "PENDING_PAYMENT" : reservation.Status);
            created = (await insert.ReadFirstOrDefaultAsync(Map))!;
        }

        await transaction.CommitAsync();
        return created;
    }

    /// <summary>
    /// Cancels the reservation, frees the spot and refunds completed payments in one transaction.
    /// Returns the cancelled reservation and whether a refund was made.
    /// </summary>
    public async Task<(Reservation Reservation, bool Refunded)> CancelAsync(Guid id)
    {
        await using NpgsqlConnection connection = await db.OpenConnectionAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        // FOR UPDATE locks the row, so two cancel requests cannot run at the same time.
        Reservation current;
        await using (var select = new NpgsqlCommand(
            $"SELECT {Columns} FROM reservations WHERE id = @id FOR UPDATE", connection, transaction))
        {
            select.AddValue("id", id);
            current = await select.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Reservation not found");
        }

        if (current.Status is "CANCELLED" or "COMPLETED")
        {
            throw new ConflictException("Reservation cannot be cancelled");
        }

        Reservation cancelled;
        await using (var update = new NpgsqlCommand(
            $"UPDATE reservations SET status = 'CANCELLED' WHERE id = @id RETURNING {Columns}",
            connection, transaction))
        {
            update.AddValue("id", id);
            cancelled = (await update.ReadFirstOrDefaultAsync(Map))!;
        }

        await using (var freeSpot = new NpgsqlCommand(
            "UPDATE parking_spots SET current_status = 'AVAILABLE' WHERE id = @spot AND current_status = 'RESERVED'",
            connection, transaction))
        {
            freeSpot.AddValue("spot", current.SpotId);
            await freeSpot.ExecuteNonQueryAsync();
        }

        int refundedPayments;
        await using (var refund = new NpgsqlCommand(
            """
            UPDATE payments SET payment_status = 'REFUNDED'
            WHERE reservation_id = @id AND payment_status = 'COMPLETED'
            """, connection, transaction))
        {
            refund.AddValue("id", id);
            refundedPayments = await refund.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return (cancelled, refundedPayments > 0);
    }

    internal static Reservation Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetGuid(2),
        r.GetNullableGuid(3),
        r.GetDateTime(4),
        r.GetDateTime(5),
        r.GetDecimal(6),
        r.GetString(7),
        r.GetDateTime(8));
}
