package driverservice.model;

import java.time.OffsetDateTime;
import java.util.UUID;

/**
 * Data from the table: notifications  (messages for the driver, use case 5)
 * type: PostgreSQL enum
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class Notification {

    private UUID id;

    private UUID driverId;

    private UUID reservationId;

    private String title;

    private String message;

    private String type;

    private Boolean isRead = false;

    private OffsetDateTime createdAt = OffsetDateTime.now();

    public Notification() {
    }

    public Notification(UUID driverId, UUID reservationId, String title, String message, String type) {
        this.driverId = driverId;
        this.reservationId = reservationId;
        this.title = title;
        this.message = message;
        this.type = type;
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public UUID getDriverId() { return driverId; }
    public void setDriverId(UUID driverId) { this.driverId = driverId; }

    public UUID getReservationId() { return reservationId; }
    public void setReservationId(UUID reservationId) { this.reservationId = reservationId; }

    public String getTitle() { return title; }
    public void setTitle(String title) { this.title = title; }

    public String getMessage() { return message; }
    public void setMessage(String message) { this.message = message; }

    public String getType() { return type; }
    public void setType(String type) { this.type = type; }

    public Boolean getIsRead() { return isRead; }
    public void setIsRead(Boolean isRead) { this.isRead = isRead; }

    public OffsetDateTime getCreatedAt() { return createdAt; }
    public void setCreatedAt(OffsetDateTime createdAt) { this.createdAt = createdAt; }
}
