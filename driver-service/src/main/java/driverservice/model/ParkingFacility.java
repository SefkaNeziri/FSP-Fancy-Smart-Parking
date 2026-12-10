package driverservice.model;

import java.math.BigDecimal;
import java.time.OffsetDateTime;
import java.util.UUID;

/**
 * Data from the table: parking_facilities  (a parking lot / garage)
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class ParkingFacility {

    private UUID id;

    private String name;

    private String address;

    private Double latitude;

    private Double longitude;

    private BigDecimal hourlyRate;

    private OffsetDateTime createdAt = OffsetDateTime.now();

    public ParkingFacility() {
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public String getName() { return name; }
    public void setName(String name) { this.name = name; }

    public String getAddress() { return address; }
    public void setAddress(String address) { this.address = address; }

    public Double getLatitude() { return latitude; }
    public void setLatitude(Double latitude) { this.latitude = latitude; }

    public Double getLongitude() { return longitude; }
    public void setLongitude(Double longitude) { this.longitude = longitude; }

    public BigDecimal getHourlyRate() { return hourlyRate; }
    public void setHourlyRate(BigDecimal hourlyRate) { this.hourlyRate = hourlyRate; }

    public OffsetDateTime getCreatedAt() { return createdAt; }
    public void setCreatedAt(OffsetDateTime createdAt) { this.createdAt = createdAt; }
}
