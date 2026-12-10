package driverservice.repository;

import driverservice.model.ParkingSpot;
import org.springframework.data.jpa.repository.JpaRepository;
import org.springframework.data.jpa.repository.Modifying;
import org.springframework.data.jpa.repository.Query;
import org.springframework.data.repository.query.Param;

import java.util.List;
import java.util.UUID;

public interface ParkingSpotRepository extends JpaRepository<ParkingSpot, UUID> {

    List<ParkingSpot> findByFacilityId(UUID facilityId);

    List<ParkingSpot> findByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);

    long countByFacilityId(UUID facilityId);

    long countByFacilityIdAndCurrentStatus(UUID facilityId, String currentStatus);

    /**
     * Reserves the spot only if it is still AVAILABLE, in one SQL statement.
     * Returns 1 if it worked, 0 if another driver was faster (prevents double booking).
     */
    @Modifying
    @Query(value = "UPDATE parking_spots SET current_status = 'RESERVED' "
            + "WHERE id = :id AND current_status = 'AVAILABLE'", nativeQuery = true)
    int reserveIfAvailable(@Param("id") UUID id);
}
