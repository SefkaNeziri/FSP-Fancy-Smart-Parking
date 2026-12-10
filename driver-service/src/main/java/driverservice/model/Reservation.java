package driverservice.model;

import java.math.BigDecimal;
import java.time.OffsetDateTime;
import java.util.UUID;

/**
 * Data from the table: reservations
 * status: PENDING_PAYMENT / PAID / CANCELLED ... (PostgreSQL enum reservation_status)
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class Reservation {

    private UUID id;

    private UUID driverId;

    private UUID spotId;

    private UUID vehicleId;

    private OffsetDateTime startTime;

    private OffsetDateTime endTime;

    private BigDecimal totalPrice;

    private String status = "PENDING_PAYMENT";

    private OffsetDateTime createdAt = OffsetDateTime.now();

    public Reservation() {
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public UUID getDriverId() { return driverId; }
    public void setDriverId(UUID driverId) { this.driverId = driverId; }

    public UUID getSpotId() { return spotId; }
    public void setSpotId(UUID spotId) { this.spotId = spotId; }

    public UUID getVehicleId() { return vehicleId; }
    public void setVehicleId(UUID vehicleId) { this.vehicleId = vehicleId; }

    public OffsetDateTime getStartTime() { return startTime; }
    public void setStartTime(OffsetDateTime startTime) { this.startTime = startTime; }

    public OffsetDateTime getEndTime() { return endTime; }
    public void setEndTime(OffsetDateTime endTime) { this.endTime = endTime; }

    public BigDecimal getTotalPrice() { return totalPrice; }
    public void setTotalPrice(BigDecimal totalPrice) { this.totalPrice = totalPrice; }

    public String getStatus() { return status; }
    public void setStatus(String status) { this.status = status; }

    public OffsetDateTime getCreatedAt() { return createdAt; }
    public void setCreatedAt(OffsetDateTime createdAt) { this.createdAt = createdAt; }
}
