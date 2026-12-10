package fsp.driverFrontend;

import fsp.driverFrontend.grpc.DriverNotificationsGrpc;
import fsp.driverFrontend.grpc.DriverRequest;
import fsp.driverFrontend.grpc.Notification;
import io.grpc.Context;
import io.grpc.ManagedChannel;
import io.grpc.ManagedChannelBuilder;
import io.grpc.Status;
import io.grpc.StatusRuntimeException;
import io.grpc.stub.StreamObserver;

import java.util.List;
import java.util.UUID;
import java.util.concurrent.TimeUnit;
import java.util.function.Consumer;

/**
 * gRPC client of the driver desktop app for notifications (use case 5).
 * Contract: proto/notifications.proto. The gateway listens for gRPC on port 5267.
 * Everything else in the app uses REST (ApiClient).
 */
public final class NotificationClient {

    private static final String GATEWAY_HOST = "localhost";
    private static final int GATEWAY_GRPC_PORT = 5267;

    // one connection for the whole app; plaintext = no TLS (local network)
    private static final ManagedChannel CHANNEL = ManagedChannelBuilder
            .forAddress(GATEWAY_HOST, GATEWAY_GRPC_PORT)
            .usePlaintext()
            .build();

    private NotificationClient() {
    }

    /** All notifications of the driver, newest first (unary call). */
    public static List<Notification> getNotifications(UUID driverId) {
        try {
            return DriverNotificationsGrpc.newBlockingStub(CHANNEL)
                    .withDeadlineAfter(10, TimeUnit.SECONDS)
                    .getNotifications(request(driverId))
                    .getNotificationsList();
        } catch (StatusRuntimeException e) {
            throw new ApiClient.ApiException(message(e));
        }
    }

    /**
     * Opens a stream: onNotification is called for every new notification while the stream is open
     * (server streaming). Returns a handle to close the stream, e.g. when the screen is left.
     * The callbacks run on a gRPC thread, not on the JavaFX thread.
     */
    public static Context.CancellableContext watchNotifications(UUID driverId,
                                                               Consumer<Notification> onNotification,
                                                               Consumer<String> onError) {
        Context.CancellableContext context = Context.current().withCancellation();
        context.run(() -> DriverNotificationsGrpc.newStub(CHANNEL).watchNotifications(request(driverId),
                new StreamObserver<>() {
                    @Override
                    public void onNext(Notification notification) {
                        onNotification.accept(notification);
                    }

                    @Override
                    public void onError(Throwable error) {
                        Status status = Status.fromThrowable(error);
                        if (status.getCode() != Status.Code.CANCELLED) {
                            onError.accept(message(new StatusRuntimeException(status)));
                        }
                    }

                    @Override
                    public void onCompleted() {
                    }
                }));
        return context;
    }

    /** Closes the connection when the app is closed. */
    public static void shutdown() {
        CHANNEL.shutdownNow();
    }

    private static DriverRequest request(UUID driverId) {
        return DriverRequest.newBuilder().setDriverId(driverId.toString()).build();
    }

    private static String message(StatusRuntimeException e) {
        // UNAVAILABLE with a cause = the connection to the gateway itself failed
        if (e.getStatus().getCode() == Status.Code.UNAVAILABLE && e.getStatus().getCause() != null) {
            return "Cannot reach the API Gateway (gRPC). Please make sure it is running.";
        }
        String description = e.getStatus().getDescription();
        return description != null ? description : "Notification error: " + e.getStatus().getCode();
    }
}
