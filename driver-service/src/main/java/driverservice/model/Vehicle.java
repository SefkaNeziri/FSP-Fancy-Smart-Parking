package driverservice.model;

import java.time.OffsetDateTime;
import java.util.UUID;

/**
 * Data from the table: vehicles  (a car that belongs to a driver)
 * Plain Java object - it is read and saved through the C# Data Service (gRPC),
 * not directly in the database.
 */
public class Vehicle {

    private UUID id;

    private UUID driverId;

    private String licensePlate;

    private String countryCode;

    private String brand;

    private String model;

    private Boolean isDefault = false;

    private OffsetDateTime createdAt = OffsetDateTime.now();

    public Vehicle() {
    }

    public UUID getId() { return id; }
    public void setId(UUID id) { this.id = id; }

    public UUID getDriverId() { return driverId; }
    public void setDriverId(UUID driverId) { this.driverId = driverId; }

    public String getLicensePlate() { return licensePlate; }
    public void setLicensePlate(String licensePlate) { this.licensePlate = licensePlate; }

    public String getCountryCode() { return countryCode; }
    public void setCountryCode(String countryCode) { this.countryCode = countryCode; }

    public String getBrand() { return brand; }
    public void setBrand(String brand) { this.brand = brand; }

    public String getModel() { return model; }
    public void setModel(String model) { this.model = model; }

    public Boolean getIsDefault() { return isDefault; }
    public void setIsDefault(Boolean isDefault) { this.isDefault = isDefault; }

    public OffsetDateTime getCreatedAt() { return createdAt; }
    public void setCreatedAt(OffsetDateTime createdAt) { this.createdAt = createdAt; }
}
