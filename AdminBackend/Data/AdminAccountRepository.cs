using Npgsql;

namespace AdminBackend.Data;

public sealed record AdminAccount(Guid Id, string Email, string PasswordHash, string FullName, bool IsActive);

/// <summary>Admin accounts in the Admin database (SQL).</summary>
public sealed class AdminAccountRepository(AdminDatabase db)
{
    public async Task<AdminAccount?> FindByEmailAsync(string email)
    {
        await using NpgsqlConnection conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id, email, password_hash, full_name, is_active FROM admin_accounts WHERE lower(email) = lower(@e)", conn);
        cmd.Parameters.AddWithValue("e", email.Trim());
        await using NpgsqlDataReader r = await cmd.ExecuteReaderAsync();
        if (!await r.ReadAsync())
        {
            return null;
        }
        return new AdminAccount(r.GetGuid(0), r.GetString(1), r.GetString(2), r.GetString(3), r.GetBoolean(4));
    }
}
