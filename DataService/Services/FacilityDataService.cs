using DataService.Data;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class FacilityDataService(FacilityRepository facilities) : FacilityData.FacilityDataBase
{
    public override async Task<FacilityList> ListFacilities(Empty request, ServerCallContext context)
    {
        var reply = new FacilityList();
        reply.Facilities.AddRange((await facilities.ListAllAsync()).Select(ToMessage));
        return reply;
    }

    public override async Task<FacilityMessage> GetFacilityById(IdRequest request, ServerCallContext context) =>
        ToMessage(await facilities.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<FacilityMessage> CreateFacility(FacilityMessage request, ServerCallContext context) =>
        ToMessage(await facilities.CreateAsync(ToEntity(request)));

    public override async Task<FacilityMessage> UpdateFacility(FacilityMessage request, ServerCallContext context)
    {
        RequiredId(request.Id, "id");
        return ToMessage(await facilities.UpdateAsync(ToEntity(request)));
    }
}
