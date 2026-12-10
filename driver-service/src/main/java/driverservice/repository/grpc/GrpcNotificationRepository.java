package driverservice.repository.grpc;

import driverservice.grpc.ExistsNotificationRequest;
import driverservice.grpc.IdRequest;
import driverservice.model.Notification;
import driverservice.repository.NotificationRepository;
import org.springframework.stereotype.Repository;

import java.util.List;
import java.util.UUID;

import static driverservice.repository.grpc.GrpcCalls.call;

@Repository
public class GrpcNotificationRepository implements NotificationRepository {

    private final DataServiceClient dataService;

    public GrpcNotificationRepository(DataServiceClient dataService) {
        this.dataService = dataService;
    }

    @Override
    public Notification save(Notification notification) {
        return GrpcMapper.toModel(call(() ->
                dataService.notifications().createNotification(GrpcMapper.toMessage(notification))));
    }

    @Override
    public List<Notification> findByDriverIdOrderByCreatedAtDesc(UUID driverId) {
        return call(() -> dataService.notifications().listNotificationsByDriver(
                IdRequest.newBuilder().setId(driverId.toString()).build()))
                .getNotificationsList().stream().map(GrpcMapper::toModel).toList();
    }

    @Override
    public boolean existsByReservationIdAndType(UUID reservationId, String type) {
        ExistsNotificationRequest request = ExistsNotificationRequest.newBuilder()
                .setReservationId(reservationId.toString())
                .setType(type)
                .build();
        return call(() -> dataService.notifications().existsNotification(request)).getExists();
    }
}
