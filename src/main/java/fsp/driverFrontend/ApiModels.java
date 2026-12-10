package fsp.driverFrontend;

import java.math.BigDecimal;
import java.time.OffsetDateTime;
import java.util.List;
import java.util.UUID;

/**
 * JSON objects returned through the API Gateway (from the Java driver-service).
 * Only the fields the desktop app needs; unknown fields are ignored.
 */
public final class ApiModels {

    private ApiModels() {
    }

    public record Driver(UUID id, String email, String firstName, String lastName, String role) {
    }

    public record Vehicle(UUID id, String licensePlate, String countryCode, Boolean isDefault) {
    }

    /** What the server returns after login or registration. */
    public record DriverProfile(String message, Driver driver, List<Vehicle> vehicles,
                                List<Reservation> activeReservations) {
    }

    public record Facility(UUID id, String name, String address, double latitude, double longitude,
                           double distanceKm, BigDecimal hourlyRate, long totalSpots, long availableSpots) {
    }

    public record Spot(UUID id, UUID facilityId, String spotNumber, String currentStatus, boolean accessible) {
    }

    public record Reservation(UUID id, UUID driverId, UUID spotId, UUID vehicleId,
                              OffsetDateTime startTime, OffsetDateTime endTime,
                              BigDecimal totalPrice, String status) {
    }

    public record Payment(UUID id, UUID reservationId, BigDecimal amount, String paymentMethod,
                          String paymentStatus, String transactionId) {
    }

    public record Notification(UUID id, String title, String message, String type, OffsetDateTime createdAt) {
    }
}
