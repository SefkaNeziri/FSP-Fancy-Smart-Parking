using Npgsql;

namespace AdminBackend.Data;

public sealed record AuditEntry(long Id, string AdminEmail, string Action, string Details, DateTimeOffset CreatedAt);

/// <summary>Log of the changes admins made (Admin database, SQL).</summary>
public sealed class AuditLogRepository(AdminDatabase db, IHttpContextAccessor http)
{
    /// <summary>The website can send the logged-in admin in the X-Admin-Email header.</summary>
    private string CurrentAdmin =>
        http.HttpContext?.Request.Headers["X-Admin-Email"].FirstOrDefault() is { Length: > 0 } email
            ? email
            : "admin-website";

    public async Task AddAsync(string action, string details)
    {
        await using NpgsqlConnection conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            "INSERT INTO admin_audit_log (admin_email, action, details) VALUES (@a, @act, @d)", conn);
        cmd.Parameters.AddWithValue("a", CurrentAdmin);
        cmd.Parameters.AddWithValue("act", action);
        cmd.Parameters.AddWithValue("d", details);
        await cmd.ExecuteNonQueryAsync();
    }

    public async Task<List<AuditEntry>> LatestAsync(int limit)
    {
        await using NpgsqlConnection conn = await db.OpenConnectionAsync();
        await using var cmd = new NpgsqlCommand(
            "SELECT id, admin_email, action, details, created_at FROM admin_audit_log ORDER BY id DESC LIMIT @l", conn);
        cmd.Parameters.AddWithValue("l", limit);
        await using NpgsqlDataReader r = await cmd.ExecuteReaderAsync();
        var list = new List<AuditEntry>();
        while (await r.ReadAsync())
        {
            list.Add(new AuditEntry(r.GetInt64(0), r.GetString(1), r.GetString(2), r.GetString(3),
                r.GetFieldValue<DateTimeOffset>(4)));
        }
        return list;
    }
}
