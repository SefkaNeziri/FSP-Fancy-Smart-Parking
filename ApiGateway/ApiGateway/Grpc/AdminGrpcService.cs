namespace ApiGateway.Grpc;

using ApiGateway.DTOs;
using ApiGateway.Grpc.Admin;
using ApiGateway.Services;
using global::Grpc.Core;
using Npgsql;

// gRPC server for the admin backend; uses the same AdminRepository as the REST endpoints
public class AdminGrpcService : AdminService.AdminServiceBase
{
    private readonly AdminRepository repository;

    public AdminGrpcService(AdminRepository repository)
    {
        this.repository = repository;
    }

    public override async Task<UserList> GetUsers(Empty request, ServerCallContext context)
    {
        var reply = new UserList();
        foreach (var u in await repository.GetUsersAsync())
        {
            reply.Users.Add(new User
            {
                Id = u.Id.ToString(), FullName = u.FullName, Email = u.Email,
                Role = u.Role, IsActive = u.IsActive
            });
        }
        return reply;
    }

    public override async Task<Empty> SetUserActive(SetUserActiveRequest request, ServerCallContext context)
    {
        bool ok = await repository.SetUserActiveAsync(ParseId(request.Id), request.IsActive);
        if (!ok) throw new RpcException(new Status(StatusCode.NotFound, "User not found."));
        return new Empty();
    }

    public override async Task<PriceList> GetPrices(Empty request, ServerCallContext context)
    {
        var reply = new PriceList();
        foreach (var p in await repository.GetPricesAsync())
        {
            reply.Prices.Add(new Price
            {
                Id = p.Id.ToString(), FacilityName = p.FacilityName,
                PricePerHour = (double)p.PricePerHour, Currency = p.Currency
            });
        }
        return reply;
    }

    public override async Task<Empty> UpdatePrice(UpdatePriceRequest request, ServerCallContext context)
    {
        bool ok = await repository.UpdatePriceAsync(ParseId(request.Id), (decimal)request.PricePerHour);
        if (!ok) throw new RpcException(new Status(StatusCode.NotFound, "Facility not found."));
        return new Empty();
    }

    public override async Task<SpotList> GetSpots(Empty request, ServerCallContext context)
    {
        var reply = new SpotList();
        foreach (var s in await repository.GetSpotsAsync())
        {
            reply.Spots.Add(new Spot
            {
                Id = s.Id.ToString(), FacilityName = s.FacilityName, SpotNumber = s.SpotNumber,
                Status = s.Status, IsAccessible = s.IsAccessible
            });
        }
        return reply;
    }

    public override async Task<Spot> CreateSpot(Spot request, ServerCallContext context)
    {
        Guid? id = await repository.CreateSpotAsync(ToDto(request));
        if (id == null)
            throw new RpcException(new Status(StatusCode.InvalidArgument,
                $"Facility '{request.FacilityName}' does not exist."));
        request.Id = id.Value.ToString();
        return request;
    }

    public override async Task<Empty> UpdateSpot(Spot request, ServerCallContext context)
    {
        bool ok = await repository.UpdateSpotAsync(ParseId(request.Id), ToDto(request));
        if (!ok) throw new RpcException(new Status(StatusCode.NotFound, "Spot not found."));
        return new Empty();
    }

    public override async Task<Empty> DeleteSpot(IdRequest request, ServerCallContext context)
    {
        try
        {
            bool ok = await repository.DeleteSpotAsync(ParseId(request.Id));
            if (!ok) throw new RpcException(new Status(StatusCode.NotFound, "Spot not found."));
            return new Empty();
        }
        catch (PostgresException e) when (e.SqlState == "23503")
        {
            throw new RpcException(new Status(StatusCode.FailedPrecondition,
                "Spot is used by reservations or reports. Set it to Unavailable instead."));
        }
    }

    private static Guid ParseId(string id) =>
        Guid.TryParse(id, out Guid guid)
            ? guid
            : throw new RpcException(new Status(StatusCode.InvalidArgument, "Invalid id."));

    private static AdminParkingSpotDto ToDto(Spot s) => new()
    {
        FacilityName = s.FacilityName, SpotNumber = s.SpotNumber,
        Status = s.Status, IsAccessible = s.IsAccessible
    };
}