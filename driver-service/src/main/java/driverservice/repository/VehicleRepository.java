package driverservice.repository;

import driverservice.model.Vehicle;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface VehicleRepository {

    Optional<Vehicle> findById(UUID id);

    List<Vehicle> findByDriverId(UUID driverId);

    /** Saves a new vehicle and returns it with its generated id. */
    Vehicle save(Vehicle vehicle);

    /** Finds a car by plate (spaces and letter case ignored). An empty country code matches any country. */
    Optional<Vehicle> findByPlate(String countryCode, String licensePlate);
}
