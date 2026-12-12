using System.Security.Cryptography;
using System.Text;
using AdminBackend.Dtos;
using Fsp.Data.Grpc;
using Grpc.Core;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Login for the admin website. Only active users with the role ADMIN are accepted.</summary>
[ApiController]
[Route("api/admin")]
public class AdminAuthController(UserData.UserDataClient users) : ControllerBase
{
    private const string WrongCredentials = "Wrong email or password";

    [HttpPost("login")]
    public async Task<ActionResult<AdminLoginResultDto>> Login([FromBody] AdminLoginDto login)
    {
        if (string.IsNullOrWhiteSpace(login.Email) || string.IsNullOrEmpty(login.Password))
        {
            return BadRequest(new { error = "Email and password are required" });
        }

        UserMessage user;
        try
        {
            user = await users.GetUserByEmailAsync(new EmailRequest { Email = login.Email });
        }
        catch (RpcException e) when (e.StatusCode == Grpc.Core.StatusCode.NotFound)
        {
            return Unauthorized(new { error = WrongCredentials });
        }

        // Same rule as for a wrong password: a non-admin account is rejected.
        if (!PasswordMatches(login.Password, user.PasswordHash) || user.Role != "ADMIN")
        {
            return Unauthorized(new { error = WrongCredentials });
        }
        if (!user.IsActive)
        {
            return StatusCode(StatusCodes.Status403Forbidden, new { error = "This account is deactivated" });
        }

        return new AdminLoginResultDto
        {
            Id = Guid.Parse(user.Id),
            FullName = $"{user.FirstName} {user.LastName}".Trim(),
            Email = user.Email,
            Role = user.Role
        };
    }

    /// <summary>BCrypt hashes (same as the Java server), plus old SHA-256 hashes for older accounts.</summary>
    private static bool PasswordMatches(string password, string hash)
    {
        if (hash.StartsWith("$2"))
        {
            return BCrypt.Net.BCrypt.Verify(password, hash);
        }
        string sha256 = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(password))).ToLowerInvariant();
        return string.Equals(sha256, hash, StringComparison.OrdinalIgnoreCase);
    }
}
