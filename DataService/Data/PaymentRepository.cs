using Npgsql;

namespace DataService.Data;

/// <summary>Table "payments".</summary>
public sealed class PaymentRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, reservation_id, amount, payment_method, payment_status::text, transaction_id, paid_at, created_at";

    public async Task<Payment> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM payments WHERE id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("Payment not found");
    }

    public async Task<List<Payment>> ListByReservationAsync(Guid reservationId)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"SELECT {Columns} FROM payments WHERE reservation_id = @reservation ORDER BY created_at");
        cmd.AddValue("reservation", reservationId);
        return await cmd.ReadAllAsync(Map);
    }

    /// <summary>
    /// Saves a payment. A COMPLETED payment also marks the reservation CONFIRMED in the same
    /// transaction, and only if the reservation is still waiting for payment (no double payment).
    /// </summary>
    public async Task<Payment> RecordAsync(Payment payment)
    {
        await using NpgsqlConnection connection = await db.OpenConnectionAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        if (payment.PaymentStatus == "COMPLETED")
        {
            await using var confirm = new NpgsqlCommand(
                """
                UPDATE reservations SET status = 'CONFIRMED'
                WHERE id = @reservation AND status = 'PENDING_PAYMENT'
                """, connection, transaction);
            confirm.AddValue("reservation", payment.ReservationId);
            if (await confirm.ExecuteNonQueryAsync() == 0)
            {
                throw new ConflictException("Reservation is not waiting for payment");
            }
        }

        Payment saved;
        await using (var insert = new NpgsqlCommand(
            $"""
             INSERT INTO payments (reservation_id, amount, payment_method, payment_status, transaction_id, paid_at)
             VALUES (@reservation, @amount, @method, @status, @transaction, @paid)
             RETURNING {Columns}
             """, connection, transaction))
        {
            insert.AddValue("reservation", payment.ReservationId);
            insert.AddValue("amount", payment.Amount);
            insert.AddValue("method", payment.PaymentMethod);
            insert.AddEnum("status", payment.PaymentStatus);
            insert.AddValue("transaction", payment.TransactionId);
            insert.AddValue("paid", payment.PaidAt);
            saved = (await insert.ReadFirstOrDefaultAsync(Map))!;
        }

        await transaction.CommitAsync();
        return saved;
    }

    private static Payment Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetGuid(1),
        r.GetDecimal(2),
        r.GetString(3),
        r.GetString(4),
        r.GetNullableString(5),
        r.GetNullableDateTime(6),
        r.GetDateTime(7));
}
