using DataService.Data;
using Fsp.Data.Grpc;
using Grpc.Core;
using static DataService.Mapping.ProtoMapper;

namespace DataService.Services;

public sealed class NotificationDataService(NotificationRepository notifications) : NotificationData.NotificationDataBase
{
    public override async Task<NotificationMessage> CreateNotification(NotificationMessage request, ServerCallContext context) =>
        ToMessage(await notifications.CreateAsync(ToEntity(request)));

    public override async Task<NotificationList> ListNotificationsByDriver(IdRequest request, ServerCallContext context)
    {
        var reply = new NotificationList();
        reply.Notifications.AddRange((await notifications.ListByDriverAsync(RequiredId(request.Id, "id"))).Select(ToMessage));
        return reply;
    }

    public override async Task<ExistsReply> ExistsNotification(ExistsNotificationRequest request, ServerCallContext context) =>
        new() { Exists = await notifications.ExistsAsync(RequiredId(request.ReservationId, "reservation_id"), request.Type) };
}
