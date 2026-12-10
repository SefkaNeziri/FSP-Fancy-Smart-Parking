package driverservice.repository;

import driverservice.model.User;
import driverservice.model.Vehicle;

import java.util.Optional;
import java.util.UUID;

/**
 * Access to user accounts. The services only know this interface; the implementation
 * (GrpcUserRepository) asks the C# Data Service over gRPC.
 */
public interface UserRepository {

    Optional<User> findById(UUID id);

    Optional<User> findByEmail(String email);

    boolean existsByEmail(String email);

    /** Saves the new driver and his first vehicle together (one transaction in the Data Service). */
    User registerDriver(User user, Vehicle vehicle);
}
