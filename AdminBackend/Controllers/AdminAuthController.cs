using AdminBackend.Data;
using AdminBackend.Dtos;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>
/// Login for the admin website. Admin accounts live in the Admin database (not in the
/// parking system), so this is the only place that checks them.
/// </summary>
[ApiController]
[Route("api/admin")]
public class AdminAuthController(AdminAccountRepository accounts, AuditLogRepository audit) : ControllerBase
{
    private const string WrongCredentials = "Wrong email or password";

    [HttpPost("login")]
    public async Task<ActionResult<AdminLoginResultDto>> Login([FromBody] AdminLoginDto login)
    {
        if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrEmpty(login.Password))
        {
            return BadRequest(new { error = "Email and password are required" });
        }

        AdminAccount? account = await accounts.FindByEmailAsync(login.Email);
        if (account is null || !BCrypt.Net.BCrypt.Verify(login.Password, account.PasswordHash))
        {
            return Unauthorized(new { error = WrongCredentials });
        }
        if (!account.IsActive)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "This account is deactivated" });
        }

        return new AdminLoginResultDto
        {
            Id = account.Id,
            FullName = account.FullName,
            Email = account.Email,
            Role = "Admin"
        };
    }

    /// <summary>The latest changes made by admins (newest first).</summary>
    [HttpGet("audit-log")]
    public async Task<IEnumerable<AuditEntry>> AuditLog([FromQuery] int limit = 50) =>
        await audit.LatestAsync(Math.Clamp(limit, 1, 500));
}
