package driverservice.repository;

import driverservice.model.ParkingSpot;

import java.util.List;
import java.util.Optional;
import java.util.UUID;

public interface ParkingSpotRepository {

    Optional<ParkingSpot> findById(UUID id);

    /** Spot numbers like "A1" can repeat across facilities; the first match is returned. */
    Optional<ParkingSpot> findBySpotNumber(String spotNumber);

    List<ParkingSpot> findByFacilityId(UUID facilityId);

    List<ParkingSpot> findByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);

    long countByFacilityId(UUID facilityId);

    long countByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);
}
