package driverservice.dto;

/**
 * Data sent when a driver adds a new vehicle.
 * Only these fields can be set by the client (no id, driverId or createdAt).
 */
public record AddVehicleRequest(
        String licensePlate,
        String brand,
        String model
) {
}
