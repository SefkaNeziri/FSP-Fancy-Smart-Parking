using DataService.Data;
using Fsp.Data.Grpc;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class VehicleDataService(VehicleRepository vehicles) : VehicleData.VehicleDataBase
{
    public override async Task<VehicleMessage> GetVehicleById(IdRequest request, ServerCallContext context) =>
        ToMessage(await vehicles.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<VehicleList> ListVehiclesByDriver(IdRequest request, ServerCallContext context)
    {
        var reply = new VehicleList();
        reply.Vehicles.AddRange((await vehicles.ListByDriverAsync(RequiredId(request.Id, "id"))).Select(ToMessage));
        return reply;
    }

    public override async Task<VehicleMessage> CreateVehicle(VehicleMessage request, ServerCallContext context) =>
        ToMessage(await vehicles.CreateAsync(ToEntity(request)));

    public override async Task<VehicleMessage> FindVehicleByPlate(PlateRequest request, ServerCallContext context) =>
        ToMessage(await vehicles.FindByPlateAsync(request.CountryCode, request.LicensePlate));
}
