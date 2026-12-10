package driverservice.repository;

import driverservice.model.Notification;

import java.util.List;
import java.util.UUID;

public interface NotificationRepository {

    Notification save(Notification notification);

    List<Notification> findByDriverIdOrderByCreatedAtDesc(UUID driverId);

    boolean existsByReservationIdAndType(UUID reservationId, String type);
}
