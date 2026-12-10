using ApiGateway.Services;
using Google.Protobuf.WellKnownTypes;
using Grpc.Core;

namespace ApiGateway.Grpc;

/// <summary>
/// gRPC service for the driver desktop app (contract: proto/notifications.proto).
/// The notifications are created and stored by the Java driver-service; the gateway reads them
/// there over REST and sends them to the app over gRPC - including a live stream of new ones.
/// </summary>
public sealed class NotificationGrpcService(BackendClient backend, IConfiguration config, ILogger<NotificationGrpcService> logger)
    : DriverNotifications.DriverNotificationsBase
{
    private TimeSpan PollInterval => TimeSpan.FromSeconds(config.GetValue("Notifications:PollSeconds", 3));

    public override async Task<NotificationList> GetNotifications(DriverRequest request, ServerCallContext context)
    {
        List<BackendNotification> notifications = await LoadAsync(request.DriverId, context.CancellationToken);

        var reply = new NotificationList();
        reply.Notifications.AddRange(notifications.Select(ToMessage));
        return reply;
    }

    /// <summary>
    /// Server streaming: the call stays open while the notifications screen is open.
    /// Every few seconds the gateway checks the driver-service and sends only the new notifications.
    /// </summary>
    public override async Task WatchNotifications(DriverRequest request, IServerStreamWriter<Notification> responseStream, ServerCallContext context)
    {
        // the notifications that exist now are already shown by GetNotifications
        var seen = new HashSet<Guid>((await LoadAsync(request.DriverId, context.CancellationToken)).Select(n => n.Id));

        while (!context.CancellationToken.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(PollInterval, context.CancellationToken);
            }
            catch (TaskCanceledException)
            {
                break; // the app closed the stream
            }

            List<BackendNotification> current = await LoadAsync(request.DriverId, context.CancellationToken);
            foreach (BackendNotification notification in current.Where(n => seen.Add(n.Id)).OrderBy(n => n.CreatedAt))
            {
                await responseStream.WriteAsync(ToMessage(notification));
            }
        }

        logger.LogInformation("Notification stream for driver {DriverId} closed", request.DriverId);
    }

    private async Task<List<BackendNotification>> LoadAsync(string driverId, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(driverId, out Guid id))
        {
            throw new RpcException(new Status(StatusCode.InvalidArgument, "driver_id must be a valid UUID"));
        }

        try
        {
            return await backend.GetOrThrowAsync<List<BackendNotification>>(
                $"{backend.DriverService}/api/drivers/{id}/notifications", cancellationToken);
        }
        catch (BackendException e)
        {
            StatusCode code = e.Status switch
            {
                404 => StatusCode.NotFound,
                400 => StatusCode.InvalidArgument,
                503 => StatusCode.Unavailable,
                _ => StatusCode.Internal
            };
            throw new RpcException(new Status(code, e.Message));
        }
    }

    private static Notification ToMessage(BackendNotification n) => new()
    {
        Id = n.Id.ToString(),
        ReservationId = n.ReservationId?.ToString() ?? "",
        Title = n.Title ?? "",
        Message = n.Message ?? "",
        Type = n.Type ?? "",
        IsRead = n.IsRead ?? false,
        CreatedAt = Timestamp.FromDateTimeOffset(n.CreatedAt)
    };

    /// <summary>Notification as returned by the Java driver-service (JSON).</summary>
    private sealed record BackendNotification(
        Guid Id,
        Guid? ReservationId,
        string? Title,
        string? Message,
        string? Type,
        bool? IsRead,
        DateTimeOffset CreatedAt);
}
