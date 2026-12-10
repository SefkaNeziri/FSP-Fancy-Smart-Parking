using DataService.Data;
using Fsp.Data.Grpc;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class SpotDataService(SpotRepository spots) : SpotData.SpotDataBase
{
    public override async Task<SpotMessage> GetSpotById(IdRequest request, ServerCallContext context) =>
        ToMessage(await spots.GetByIdAsync(RequiredId(request.Id, "id")));

    public override async Task<SpotMessage> FindSpotByNumber(SpotNumberRequest request, ServerCallContext context) =>
        ToMessage(await spots.FindByNumberAsync(request.SpotNumber));

    public override async Task<SpotList> ListSpots(ListSpotsRequest request, ServerCallContext context)
    {
        var reply = new SpotList();
        reply.Spots.AddRange((await spots.ListAsync(OptionalId(request.FacilityId), request.Status)).Select(ToMessage));
        return reply;
    }

    public override async Task<CountReply> CountSpots(ListSpotsRequest request, ServerCallContext context) =>
        new() { Count = await spots.CountAsync(OptionalId(request.FacilityId), request.Status) };

    public override async Task<SpotMessage> CreateSpot(SpotMessage request, ServerCallContext context) =>
        ToMessage(await spots.CreateAsync(ToEntity(request)));

    public override async Task<SpotMessage> UpdateSpot(SpotMessage request, ServerCallContext context)
    {
        RequiredId(request.Id, "id");
        return ToMessage(await spots.UpdateAsync(ToEntity(request)));
    }

    public override async Task<Empty> DeleteSpot(IdRequest request, ServerCallContext context)
    {
        await spots.DeleteAsync(RequiredId(request.Id, "id"));
        return new Empty();
    }
}
