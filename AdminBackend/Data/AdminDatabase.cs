using Npgsql;

namespace AdminBackend.Data;

/// <summary>
/// The Admin database (PostgreSQL, default name "fsp_admin"). Only the Admin backend uses it.
/// It holds what belongs to the administration and not to the parking system itself:
/// the admin accounts (login for the admin website) and the log of every change an admin made.
/// Parking data (users, facilities, spots) stays in the Parking Facility Database and is reached
/// through the Parking application server over gRPC.
/// </summary>
public sealed class AdminDatabase(NpgsqlDataSource dataSource, string connectionString, string schema, ILogger<AdminDatabase> logger)
{
    // Same tables as database/admin_schema.sql, created on start so a fresh database just works.
    // They live in their own schema (default "admin"), so the Admin database can also be a separate
    // schema inside an existing hosted PostgreSQL (e.g. Supabase) without any manual setup.
    private const string Tables = """
        CREATE TABLE IF NOT EXISTS admin_accounts (
            id            UUID PRIMARY KEY DEFAULT gen_random_uuid(),
            email         VARCHAR(255) NOT NULL UNIQUE,
            password_hash VARCHAR(255) NOT NULL,
            full_name     VARCHAR(200) NOT NULL,
            is_active     BOOLEAN NOT NULL DEFAULT TRUE,
            created_at    TIMESTAMPTZ NOT NULL DEFAULT now()
        );
        CREATE TABLE IF NOT EXISTS admin_audit_log (
            id          BIGSERIAL PRIMARY KEY,
            admin_email VARCHAR(255) NOT NULL,
            action      VARCHAR(100) NOT NULL,
            details     TEXT NOT NULL,
            created_at  TIMESTAMPTZ NOT NULL DEFAULT now()
        );
        """;

    public NpgsqlConnection OpenConnection() => dataSource.OpenConnection();

    public async Task<NpgsqlConnection> OpenConnectionAsync() => await dataSource.OpenConnectionAsync();

    /// <summary>Creates the database (if allowed), the tables and a first admin account when there is none.</summary>
    public async Task InitializeAsync(IConfiguration config)
    {
        await CreateDatabaseIfMissingAsync();

        await using NpgsqlConnection conn = await OpenConnectionAsync();
        string safeSchema = schema.Replace("\"", "");
        await using (var create = new NpgsqlCommand($"CREATE SCHEMA IF NOT EXISTS \"{safeSchema}\"", conn))
        {
            await create.ExecuteNonQueryAsync();
        }
        await using (var create = new NpgsqlCommand(Tables, conn))
        {
            await create.ExecuteNonQueryAsync();
        }
        logger.LogInformation("Admin database: tables ready in schema {Schema}", safeSchema);

        await using var count = new NpgsqlCommand("SELECT COUNT(*) FROM admin_accounts", conn);
        if ((long)(await count.ExecuteScalarAsync())! == 0)
        {
            string email = config["AdminDb:FirstAdmin:Email"] ?? "admin@fsp.dk";
            string password = config["AdminDb:FirstAdmin:Password"] ?? "admin123";
            await using var insert = new NpgsqlCommand(
                "INSERT INTO admin_accounts (email, password_hash, full_name) VALUES (@e, @h, @n)", conn);
            insert.Parameters.AddWithValue("e", email.ToLowerInvariant());
            insert.Parameters.AddWithValue("h", BCrypt.Net.BCrypt.HashPassword(password));
            insert.Parameters.AddWithValue("n", "System Admin");
            await insert.ExecuteNonQueryAsync();
            logger.LogInformation("Admin database: created the first admin account {Email}", email);
        }
    }

    /// <summary>On a local PostgreSQL the database is created automatically; on a hosted one it must exist.</summary>
    private async Task CreateDatabaseIfMissingAsync()
    {
        var target = new NpgsqlConnectionStringBuilder(connectionString);
        if (string.IsNullOrEmpty(target.Database))
        {
            return;
        }
        var maintenance = new NpgsqlConnectionStringBuilder(connectionString) { Database = "postgres" };
        try
        {
            await using var conn = new NpgsqlConnection(maintenance.ConnectionString);
            await conn.OpenAsync();
            await using var exists = new NpgsqlCommand("SELECT 1 FROM pg_database WHERE datname = @d", conn);
            exists.Parameters.AddWithValue("d", target.Database);
            if (await exists.ExecuteScalarAsync() is null)
            {
                // Database names cannot be parameters; the name comes from our own configuration.
                await using var create = new NpgsqlCommand($"CREATE DATABASE \"{target.Database.Replace("\"", "")}\"", conn);
                await create.ExecuteNonQueryAsync();
                logger.LogInformation("Admin database: created database {Database}", target.Database);
            }
        }
        catch (Exception e) when (e is NpgsqlException or PostgresException)
        {
            logger.LogWarning("Admin database: could not check/create database {Database} ({Message})",
                target.Database, e.Message);
        }
    }
}
