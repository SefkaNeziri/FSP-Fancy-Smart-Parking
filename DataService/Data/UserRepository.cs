using Npgsql;

namespace DataService.Data;

/// <summary>Table "users" (drivers, staff and admins - the role column tells them apart).</summary>
public sealed class UserRepository(NpgsqlDataSource db)
{
    private const string Columns =
        "id, email, password_hash, first_name, last_name, phone_number, role, is_active, created_at, updated_at";

    public async Task<User> GetByIdAsync(Guid id)
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM users WHERE id = @id");
        cmd.AddValue("id", id);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("User not found");
    }

    public async Task<User> GetByEmailAsync(string email)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"SELECT {Columns} FROM users WHERE lower(email) = lower(@email)");
        cmd.AddValue("email", email.Trim());
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("User not found");
    }

    public async Task<bool> ExistsByEmailAsync(string email)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            "SELECT EXISTS (SELECT 1 FROM users WHERE lower(email) = lower(@email))");
        cmd.AddValue("email", email.Trim());
        return (bool)(await cmd.ExecuteScalarAsync())!;
    }

    public async Task<List<User>> ListAllAsync()
    {
        await using NpgsqlCommand cmd = db.CreateCommand($"SELECT {Columns} FROM users ORDER BY created_at");
        return await cmd.ReadAllAsync(Map);
    }

    public async Task<User> SetActiveAsync(Guid id, bool isActive)
    {
        await using NpgsqlCommand cmd = db.CreateCommand(
            $"UPDATE users SET is_active = @active, updated_at = now() WHERE id = @id RETURNING {Columns}");
        cmd.AddValue("id", id);
        cmd.AddValue("active", isActive);
        return await cmd.ReadFirstOrDefaultAsync(Map) ?? throw new NotFoundException("User not found");
    }

    /// <summary>Creates the driver account and the first vehicle together (all or nothing).</summary>
    public async Task<User> RegisterDriverAsync(User user, Vehicle vehicle)
    {
        await using NpgsqlConnection connection = await db.OpenConnectionAsync();
        await using NpgsqlTransaction transaction = await connection.BeginTransactionAsync();

        User created;
        await using (var insertUser = new NpgsqlCommand(
            $"""
             INSERT INTO users (email, password_hash, first_name, last_name, phone_number, role)
             VALUES (@email, @hash, @first, @last, @phone, @role)
             RETURNING {Columns}
             """, connection, transaction))
        {
            insertUser.AddValue("email", user.Email.Trim());
            insertUser.AddValue("hash", user.PasswordHash);
            insertUser.AddValue("first", user.FirstName);
            insertUser.AddValue("last", user.LastName);
            insertUser.AddValue("phone", user.PhoneNumber);
            insertUser.AddValue("role", string.IsNullOrWhiteSpace(user.Role) ? "DRIVER" : user.Role);
            created = (await insertUser.ReadFirstOrDefaultAsync(Map))!;
        }

        await using (var insertVehicle = new NpgsqlCommand(
            """
            INSERT INTO vehicles (driver_id, license_plate, country_code, brand, model, is_default)
            VALUES (@driver, @plate, @country, @brand, @model, true)
            """, connection, transaction))
        {
            insertVehicle.AddValue("driver", created.Id);
            insertVehicle.AddValue("plate", vehicle.LicensePlate);
            insertVehicle.AddValue("country", vehicle.CountryCode);
            insertVehicle.AddValue("brand", vehicle.Brand);
            insertVehicle.AddValue("model", vehicle.Model);
            await insertVehicle.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
        return created;
    }

    private static User Map(NpgsqlDataReader r) => new(
        r.GetGuid(0),
        r.GetString(1),
        r.GetString(2),
        r.GetNullableString(3),
        r.GetNullableString(4),
        r.GetNullableString(5),
        r.GetString(6),
        r.GetBoolean(7),
        r.GetDateTime(8),
        r.GetDateTime(9));
}
