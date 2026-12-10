using DataService.Data;
using Fsp.Data.Grpc;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class IllegalParkingDataService(IllegalParkingRepository reports) : IllegalParkingData.IllegalParkingDataBase
{
    public override async Task<IllegalParkingReportMessage> CreateReport(IllegalParkingReportMessage request, ServerCallContext context) =>
        ToMessage(await reports.CreateAsync(ToEntity(request)));
}
