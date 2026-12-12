using AdminBackend.Dtos;
using AdminBackend.Services;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;
using Microsoft.AspNetCore.Mvc;

namespace AdminBackend.Controllers;

/// <summary>Use case 10: manage user accounts.</summary>
[ApiController]
[Route("api/users")]
public class UsersController(UserData.UserDataClient users) : ControllerBase
{
    [HttpGet]
    public async Task<IEnumerable<UserAccountDto>> GetUsers()
    {
        UserList list = await users.ListUsersAsync(new Empty());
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
        await users.SetUserActiveAsync(new SetUserActiveRequest { Id = id.ToString(), IsActive = status.IsActive });
        return NoContent();
    }
}
