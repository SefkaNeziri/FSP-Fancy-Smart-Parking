package driverservice.model;

import java.time.OffsetDateTime;
import java.util.UUID;

/**
 * Data from the table: illegal_parking_reports  (written by parking staff)
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class IllegalParkingReport {

    private UUID id;

    private UUID spotId;

    // null when the car is not registered in the system
    private UUID vehicleId;

    private String countryCode;

    private String licensePlate;

    private String note;

    private OffsetDateTime createdAt;

    public IllegalParkingReport() {
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public UUID getSpotId() { return spotId; }
    public void setSpotId(UUID spotId) { this.spotId = spotId; }

    public UUID getVehicleId() { return vehicleId; }
    public void setVehicleId(UUID vehicleId) { this.vehicleId = vehicleId; }

    public String getCountryCode() { return countryCode; }
    public void setCountryCode(String countryCode) { this.countryCode = countryCode; }

    public String getLicensePlate() { return licensePlate; }
    public void setLicensePlate(String licensePlate) { this.licensePlate = licensePlate; }

    public String getNote() { return note; }
    public void setNote(String note) { this.note = note; }

    public OffsetDateTime getCreatedAt() { return createdAt; }
    public void setCreatedAt(OffsetDateTime createdAt) { this.createdAt = createdAt; }
}
