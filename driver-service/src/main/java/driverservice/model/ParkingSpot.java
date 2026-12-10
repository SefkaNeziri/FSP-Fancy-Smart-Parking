package driverservice.model;

import java.util.UUID;

/**
 * Data from the table: parking_spots  (one place inside a facility)
 * currentStatus: AVAILABLE / RESERVED / ... (PostgreSQL enum spot_status)
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class ParkingSpot {

    private UUID id;

    private UUID facilityId;

    private String spotNumber;

    private String currentStatus = "AVAILABLE";

    private boolean accessible;

    public ParkingSpot() {
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public UUID getFacilityId() { return facilityId; }
    public void setFacilityId(UUID facilityId) { this.facilityId = facilityId; }

    public String getSpotNumber() { return spotNumber; }
    public void setSpotNumber(String spotNumber) { this.spotNumber = spotNumber; }

    public String getCurrentStatus() { return currentStatus; }
    public void setCurrentStatus(String currentStatus) { this.currentStatus = currentStatus; }

    public boolean isAccessible() { return accessible; }
    public void setAccessible(boolean accessible) { this.accessible = accessible; }
}
