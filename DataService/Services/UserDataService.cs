using DataService.Data;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class UserDataService(UserRepository users) : UserData.UserDataBase
{
    public override async Task<UserMessage> GetUserById(IdRequest request, ServerCallContext context) =>
        ToMessage(await users.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<UserMessage> GetUserByEmail(EmailRequest request, ServerCallContext context) =>
        ToMessage(await users.GetByEmailAsync(request.Email));

    public override async Task<ExistsReply> ExistsByEmail(EmailRequest request, ServerCallContext context) =>
        new() { Exists = await users.ExistsByEmailAsync(request.Email) };

    public override async Task<UserList> ListUsers(Empty request, ServerCallContext context)
    {
        var reply = new UserList();
        reply.Users.AddRange((await users.ListAllAsync()).Select(ToMessage));
        return reply;
    }

    public override async Task<UserMessage> SetUserActive(SetUserActiveRequest request, ServerCallContext context) =>
        ToMessage(await users.SetActiveAsync(RequiredId(request.Id, "id"), request.IsActive));

    public override async Task<UserMessage> RegisterDriver(RegisterDriverRequest request, ServerCallContext context)
    {
        if (request.User is null || request.Vehicle is null)
        {
            throw new ArgumentException("Both user and vehicle are required");
        }
        return ToMessage(await users.RegisterDriverAsync(ToEntity(request.User), ToEntity(request.Vehicle)));
    }
}
