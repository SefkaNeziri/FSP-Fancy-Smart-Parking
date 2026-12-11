using AdminBackend.Data;
using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Admin.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Use case 10: manage user accounts (through the Parking application server).</summary>
[ApiController]
[Route("api/users")]
public class UsersController(ParkingAdmin.ParkingAdminClient parking, AuditLogRepository audit) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<UserAccountDto>> GetUsers()
    {
        AdminUserList list = await parking.ListUsersAsync(new Empty());
        return list.Users.Select(u => new UserAccountDto
        {
            Id = Guid.Parse(u.Id),
            FullName = $"{u.FirstName} {u.LastName}".Trim(),
            Email = u.Email,
            Role = AdminMapping.RoleLabel(u.Role),
            IsActive = u.IsActive
        });
    }

    [HttpPatch("{id:guid}/status")]
    public async Task<IActionResult> SetUserStatus(Guid id, [FromBody] UserStatusDto status)
    {
        AdminUser user = await parking.SetUserActiveAsync(new AdminSetUserActiveRequest
        {
            Id = id.ToString(),
            IsActive = status.IsActive
        });
        await audit.AddAsync(status.IsActive ? "USER_ACTIVATED" : "USER_DEACTIVATED", user.Email);
        return NoContent();
    }
}
