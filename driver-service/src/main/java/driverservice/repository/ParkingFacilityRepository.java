package driverservice.repository;

import driverservice.model.ParkingFacility;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface ParkingFacilityRepository {

    List<ParkingFacility> findAll();

    Optional<ParkingFacility> findById(UUID id);
}
